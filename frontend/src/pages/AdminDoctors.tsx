import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react'
import {
  assignRole,
  createDoctor,
  listDoctors,
  listUsers,
  registerUser,
  setAccountEnabled,
  type DoctorSummary,
  type UserSummary,
} from '../api/client'
import { useAuth } from '../auth/useAuth'
import {
  EMPTY_FORM,
  SPECIALIZATIONS,
  buildRows,
  normalisePhone,
  readGraceDays,
  specializationLabel,
  validateDoctorForm,
  validateLogin,
  wantsLogin,
  type DoctorForm,
  type DoctorRow,
  type FormErrors,
} from '../admin/doctors'

const GRACE_DAYS = readGraceDays(import.meta.env.VITE_ACCOUNT_GRACE_DAYS)

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; doctors: DoctorSummary[]; users: UserSummary[] }

// A row action waiting for the admin to confirm it.
type Pending = { action: 'disable' | 'enable'; row: DoctorRow & { status: { login: UserSummary } } }

// A login that was created but not yet linked to its doctor record (the second request failed).
// Kept so "Link login" retries only the link, instead of registering the same email again.
type UnlinkedLogin = { userId: string; doctorId: string; email: string }

function messageOf(err: unknown, fallback: string): string {
  return err instanceof Error && err.message ? err.message : fallback
}

// For a message placed mid-sentence: drops the API's own closing full stop.
function clause(err: unknown): string {
  return messageOf(err, 'unknown error').replace(/\.+$/, '')
}

function formatDate(date: Date): string {
  return date.toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' })
}

export function AdminDoctors() {
  const { session } = useAuth()
  const token = session?.token
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [notice, setNotice] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [pending, setPending] = useState<Pending | null>(null)
  const [showAdd, setShowAdd] = useState(false)
  const [loginFor, setLoginFor] = useState<string | null>(null)
  const [unlinked, setUnlinked] = useState<UnlinkedLogin | null>(null)

  const load = useCallback(async (authToken: string) => {
    const [doctors, users] = await Promise.all([listDoctors(authToken), listUsers(authToken)])
    setState({ kind: 'ready', doctors, users })
  }, [])

  useEffect(() => {
    if (!token) return
    let cancelled = false
    Promise.all([listDoctors(token), listUsers(token)])
      .then(([doctors, users]) => !cancelled && setState({ kind: 'ready', doctors, users }))
      .catch((err: unknown) => !cancelled && setState({ kind: 'error', message: messageOf(err, 'Could not load doctors') }))
    return () => {
      cancelled = true
    }
  }, [token])

  const rows = useMemo(() => (state.kind === 'ready' ? buildRows(state.doctors, state.users, GRACE_DAYS) : []), [state])
  const existingEmails = useMemo(
    () => new Set(state.kind === 'ready' ? state.users.map((u) => u.email.toLowerCase()) : []),
    [state],
  )

  // Runs one change, then reloads both lists so statuses come from the API rather than local guesses.
  const run = async (work: (authToken: string) => Promise<string>): Promise<boolean> => {
    if (!token || busy) return false
    setBusy(true)
    setActionError(null)
    setNotice(null)
    try {
      const done = await work(token)
      setNotice(done)
      return true
    } catch (err) {
      setActionError(messageOf(err, 'Something went wrong. Try again.'))
      return false
    } finally {
      try {
        await load(token)
      } catch (err) {
        setActionError(messageOf(err, 'Could not refresh the list'))
      }
      setBusy(false)
    }
  }

  // Creates the login (always a Patient on the API), then makes it this doctor's login. Each failure message
  // says which step failed and what to press next. `lead` is put in front, e.g. "Dr. Rao is added. ".
  const createAndLinkLogin = async (
    authToken: string,
    doctor: { id: string; name: string },
    login: { email: string; password: string },
    lead: string,
  ) => {
    let userId: string
    try {
      userId = await registerUser({ name: doctor.name, email: login.email, password: login.password }, authToken)
    } catch (err) {
      throw new Error(`${lead}The login wasn\u2019t created: ${clause(err)}. Use Create login on their row to try again.`)
    }
    try {
      await assignRole(userId, { role: 'Doctor', doctorId: doctor.id }, authToken)
      setUnlinked(null)
    } catch (err) {
      setUnlinked({ userId, doctorId: doctor.id, email: login.email })
      throw new Error(
        `${lead}The login ${login.email} was created but isn\u2019t linked to ${doctor.name} yet: ${clause(err)}. Use Link login on their row to try again.`,
      )
    }
  }

  const confirmPending = async () => {
    if (!pending) return
    const { action, row } = pending
    const ok = await run(async (authToken) => {
      await setAccountEnabled(row.status.login.id, action === 'enable', authToken)
      return action === 'enable'
        ? `${row.doctor.name} is active again and can sign in.`
        : `${row.doctor.name} is removed and can\u2019t sign in. Reactivate before ${formatDate(new Date(Date.now() + GRACE_DAYS * 86_400_000))} to keep their details.`
    })
    if (ok) setPending(null)
  }

  return (
    <section className="page">
      <div className="page-head">
        <h1>Doctors</h1>
        {notice && (
          <span className="notice" role="status">
            {notice}
          </span>
        )}
        {state.kind === 'ready' && !showAdd && (
          <button
            type="button"
            className="btn btn-primary btn-head"
            onClick={() => {
              setShowAdd(true)
              setNotice(null)
              setActionError(null)
            }}
          >
            Add doctor
          </button>
        )}
      </div>

      {actionError && (
        <p className="error" role="alert">
          {actionError}
        </p>
      )}

      {showAdd && (
        <AddDoctorForm
          busy={busy}
          existingEmails={existingEmails}
          onCancel={() => setShowAdd(false)}
          onSubmit={async (form) => {
            // Once the record exists, a failed login step must not leave the form open: submitting again would
            // add the same doctor twice. The row's Create login or Link login button finishes the job instead.
            let recordCreated = false
            const ok = await run(async (authToken) => {
              const name = form.name.trim()
              const id = await createDoctor(
                {
                  name,
                  specialization: form.specialization,
                  licenseNumber: form.licenseNumber.trim(),
                  contactInfo: normalisePhone(form.contactInfo),
                  hospitalAffiliation: form.hospitalAffiliation.trim(),
                },
                authToken,
              )
              recordCreated = true
              if (!wantsLogin(form)) return `${name} is added. Create a login on their row so they can sign in.`
              const email = form.email.trim()
              await createAndLinkLogin(authToken, { id, name }, { email, password: form.password }, `${name} is added. `)
              return `${name} is added and can sign in as ${email}.`
            })
            if (ok || recordCreated) setShowAdd(false)
          }}
        />
      )}

      {pending && (
        <div className={pending.action === 'disable' ? 'confirm confirm-danger' : 'confirm'} role="alertdialog" aria-label="Confirm change">
          <span>
            {pending.action === 'disable' ? (
              <>
                <strong>Remove {pending.row.doctor.name}?</strong> Their login is disabled now and patients can&rsquo;t book them. If
                you don&rsquo;t reactivate it within {GRACE_DAYS} days, their name, licence number, contact details and free slots
                are deleted permanently. Past appointments stay, with no name on them.
              </>
            ) : (
              <>
                <strong>Reactivate {pending.row.doctor.name}?</strong> They can sign in again, patients can book them, and the
                pending deletion is cancelled.
              </>
            )}
          </span>
          <div className="confirm-actions">
            <button type="button" className="btn btn-outline" onClick={() => setPending(null)} disabled={busy}>
              Keep as is
            </button>
            <button
              type="button"
              className={pending.action === 'disable' ? 'btn btn-danger' : 'btn btn-primary btn-sm'}
              onClick={confirmPending}
              disabled={busy}
            >
              {pending.action === 'disable' ? 'Remove' : 'Reactivate'}
            </button>
          </div>
        </div>
      )}

      {state.kind === 'loading' && <p className="muted">Loading doctors…</p>}
      {state.kind === 'error' && (
        <p className="error" role="alert">
          {state.message}
        </p>
      )}
      {state.kind === 'ready' && rows.length === 0 && (
        <div className="card">
          <p>No doctors yet.</p>
          <p className="muted">Add the first one with Add doctor. Patients can only book doctors listed here.</p>
        </div>
      )}
      {state.kind === 'ready' && rows.length > 0 && (
        <div className="table-wrap">
          <table className="table table-cards">
            <thead>
              <tr>
                <th scope="col">Name</th>
                <th scope="col">Specialization</th>
                <th scope="col">Hospital</th>
                <th scope="col">Status</th>
                <th scope="col">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <DoctorTableRow
                  key={row.doctor.doctorID}
                  row={row}
                  busy={busy}
                  unlinked={unlinked?.doctorId === row.doctor.doctorID ? unlinked : null}
                  loginOpen={loginFor === row.doctor.doctorID}
                  existingEmails={existingEmails}
                  onAsk={(action) => {
                    if (row.status.kind === 'active' || row.status.kind === 'disabled') {
                      setNotice(null)
                      setPending({ action, row: { doctor: row.doctor, status: row.status } })
                    }
                  }}
                  onToggleLogin={(open) => setLoginFor(open ? row.doctor.doctorID : null)}
                  onCreateLogin={async (email, password) => {
                    const ok = await run(async (authToken) => {
                      await createAndLinkLogin(authToken, { id: row.doctor.doctorID, name: row.doctor.name }, { email, password }, '')
                      return `${row.doctor.name} can now sign in as ${email}.`
                    })
                    // Close either way: after a partial failure the retry is the Link login button, not this form.
                    setLoginFor(null)
                    return ok
                  }}
                  onRetryLink={(retry) =>
                    run(async (authToken) => {
                      await assignRole(retry.userId, { role: 'Doctor', doctorId: retry.doctorId }, authToken)
                      setUnlinked(null)
                      return `${row.doctor.name} can now sign in as ${retry.email}.`
                    })
                  }
                />
              ))}
            </tbody>
          </table>
        </div>
      )}

      <p className="api-note">
        <strong>API:</strong> GET /Doctors/GetAllDoctorsAsync, GET /Auth/UsersAsync, POST /Doctors/CreateDoctorRecordAsync, POST
        /Auth/RegistorUserAsync then PUT /Auth/&#123;id&#125;/RoleAsync for the login, POST /Auth/&#123;id&#125;/DisableAsync and
        EnableAsync. Removed doctors are deleted {GRACE_DAYS} days after removal.
      </p>
    </section>
  )
}

function DoctorTableRow({
  row,
  busy,
  unlinked,
  loginOpen,
  existingEmails,
  onAsk,
  onToggleLogin,
  onCreateLogin,
  onRetryLink,
}: Readonly<{
  row: DoctorRow
  busy: boolean
  unlinked: UnlinkedLogin | null
  loginOpen: boolean
  existingEmails: ReadonlySet<string>
  onAsk: (action: 'disable' | 'enable') => void
  onToggleLogin: (open: boolean) => void
  onCreateLogin: (email: string, password: string) => Promise<boolean>
  onRetryLink: (retry: UnlinkedLogin) => Promise<boolean>
}>) {
  const { doctor, status } = row
  return (
    <>
      <tr>
        <td className="cell-primary">
          <span className="strong">{doctor.name}</span>
          {status.kind !== 'no-login' && status.kind !== 'removed' && <span className="sub">{status.login.email}</span>}
        </td>
        <td data-label="Specialization">{specializationLabel(doctor.specialization)}</td>
        <td data-label="Hospital">{doctor.hospitalAffiliation}</td>
        <td data-label="Status">
          {status.kind === 'active' && <span className="pill pill-ok">Active</span>}
          {status.kind === 'disabled' && (
            <span className="pill pill-bad" title={`Removed on ${formatDate(status.disabledAt)}`}>
              Removed, deleted after {formatDate(status.purgeAfter)}
            </span>
          )}
          {status.kind === 'no-login' && <span className="pill pill-muted">No login yet</span>}
          {status.kind === 'removed' && <span className="pill pill-muted">Deleted</span>}
        </td>
        <td className="cell-actions">
          <div className="row-actions">
            {status.kind === 'active' && (
              <button type="button" className="btn btn-row" onClick={() => onAsk('disable')} disabled={busy}>
                Remove
              </button>
            )}
            {status.kind === 'disabled' && (
              <button type="button" className="btn btn-row" onClick={() => onAsk('enable')} disabled={busy}>
                Reactivate
              </button>
            )}
            {status.kind === 'no-login' && unlinked && (
              <button type="button" className="btn btn-soft" onClick={() => onRetryLink(unlinked)} disabled={busy}>
                Link login
              </button>
            )}
            {status.kind === 'no-login' && !unlinked && !loginOpen && (
              <button type="button" className="btn btn-row" onClick={() => onToggleLogin(true)} disabled={busy}>
                Create login
              </button>
            )}
          </div>
        </td>
      </tr>
      {loginOpen && status.kind === 'no-login' && (
        <tr className="row-form">
          <td colSpan={5}>
            <CreateLoginForm
              doctorName={doctor.name}
              busy={busy}
              existingEmails={existingEmails}
              onCancel={() => onToggleLogin(false)}
              onSubmit={onCreateLogin}
            />
          </td>
        </tr>
      )}
    </>
  )
}

function FieldError({ id, message }: Readonly<{ id: string; message?: string }>) {
  return message ? (
    <span id={id} className="field-error">
      {message}
    </span>
  ) : null
}

function AddDoctorForm({
  busy,
  existingEmails,
  onCancel,
  onSubmit,
}: Readonly<{
  busy: boolean
  existingEmails: ReadonlySet<string>
  onCancel: () => void
  onSubmit: (form: DoctorForm) => Promise<void>
}>) {
  const [form, setForm] = useState<DoctorForm>(EMPTY_FORM)
  const [errors, setErrors] = useState<FormErrors>({})

  const field = (key: keyof DoctorForm) => ({
    id: `doctor-${key}`,
    value: form[key],
    'aria-invalid': errors[key] ? true : undefined,
    'aria-describedby': errors[key] ? `doctor-${key}-error` : undefined,
    onChange: (e: { target: { value: string } }) => setForm((f) => ({ ...f, [key]: e.target.value })),
  })

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const found = validateDoctorForm(form, existingEmails)
    setErrors(found)
    if (Object.keys(found).length === 0) await onSubmit(form)
  }

  return (
    <form className="card form-card" onSubmit={submit} noValidate aria-label="Add doctor">
      <h2>Add doctor</h2>
      <div className="form-grid">
        <label htmlFor="doctor-name">
          Name
          <input {...field('name')} maxLength={20} autoComplete="off" placeholder="Dr. Ananya Rao" />
          <FieldError id="doctor-name-error" message={errors.name} />
        </label>
        <label htmlFor="doctor-specialization">
          Specialization
          <select {...field('specialization')}>
            <option value="">Pick one</option>
            {SPECIALIZATIONS.map((s) => (
              <option key={s.value} value={s.value}>
                {s.label}
              </option>
            ))}
          </select>
          <FieldError id="doctor-specialization-error" message={errors.specialization} />
        </label>
        <label htmlFor="doctor-licenseNumber">
          Licence number
          <input {...field('licenseNumber')} maxLength={20} autoComplete="off" />
          <FieldError id="doctor-licenseNumber-error" message={errors.licenseNumber} />
        </label>
        <label htmlFor="doctor-contactInfo">
          Phone
          <input {...field('contactInfo')} inputMode="tel" autoComplete="off" placeholder="98765 43210" />
          <FieldError id="doctor-contactInfo-error" message={errors.contactInfo} />
        </label>
        <label htmlFor="doctor-hospitalAffiliation" className="span-2">
          Hospital
          <input {...field('hospitalAffiliation')} maxLength={50} autoComplete="off" />
          <FieldError id="doctor-hospitalAffiliation-error" message={errors.hospitalAffiliation} />
        </label>
      </div>

      <fieldset className="form-grid">
        <legend>
          Login <span className="muted">(optional, so they can sign in; you can add it later)</span>
        </legend>
        <label htmlFor="doctor-email">
          Email
          <input {...field('email')} type="email" autoComplete="off" />
          <FieldError id="doctor-email-error" message={errors.email} />
        </label>
        <label htmlFor="doctor-password">
          Temporary password
          <input {...field('password')} type="password" autoComplete="new-password" />
          <FieldError id="doctor-password-error" message={errors.password} />
        </label>
        <p className="muted span-2">Give the doctor this password yourself. There&rsquo;s no way to change it in the app yet.</p>
      </fieldset>

      <div className="form-actions">
        <button type="button" className="btn btn-outline" onClick={onCancel} disabled={busy}>
          Cancel
        </button>
        <button type="submit" className="btn btn-primary" disabled={busy}>
          {busy ? 'Adding…' : 'Add doctor'}
        </button>
      </div>
    </form>
  )
}

function CreateLoginForm({
  doctorName,
  busy,
  existingEmails,
  onCancel,
  onSubmit,
}: Readonly<{
  doctorName: string
  busy: boolean
  existingEmails: ReadonlySet<string>
  onCancel: () => void
  onSubmit: (email: string, password: string) => Promise<boolean>
}>) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [errors, setErrors] = useState<FormErrors>({})

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const found = validateLogin({ email, password }, existingEmails)
    setErrors(found)
    if (Object.keys(found).length === 0) await onSubmit(email.trim(), password)
  }

  return (
    <form className="inline-form" onSubmit={submit} noValidate aria-label={`Create a login for ${doctorName}`}>
      <label htmlFor="login-email">
        Email for {doctorName}
        <input
          id="login-email"
          type="email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          autoComplete="off"
          aria-invalid={errors.email ? true : undefined}
          aria-describedby={errors.email ? 'login-email-error' : undefined}
        />
        <FieldError id="login-email-error" message={errors.email} />
      </label>
      <label htmlFor="login-password">
        Temporary password
        <input
          id="login-password"
          type="password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          autoComplete="new-password"
          aria-invalid={errors.password ? true : undefined}
          aria-describedby={errors.password ? 'login-password-error' : undefined}
        />
        <FieldError id="login-password-error" message={errors.password} />
      </label>
      <div className="form-actions">
        <button type="button" className="btn btn-outline" onClick={onCancel} disabled={busy}>
          Cancel
        </button>
        <button type="submit" className="btn btn-primary btn-sm" disabled={busy}>
          {busy ? 'Creating…' : 'Create login'}
        </button>
      </div>
    </form>
  )
}
