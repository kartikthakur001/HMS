import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react'
import {
  createDoctor,
  inviteDoctor,
  listDoctors,
  listUsers,
  resendInvite,
  setAccountEnabled,
  setHospitalLocation,
  type DoctorSummary,
  type HospitalLocation,
  type InviteResult,
  type UserSummary,
} from '../api/client'
import { useAuth } from '../auth/useAuth'
import {
  EMPTY_FORM,
  SPECIALIZATIONS,
  buildRows,
  locationFormOf,
  normalisePhone,
  readGraceDays,
  specializationLabel,
  toHospitalLocation,
  validateDoctorForm,
  validateLocation,
  validateLogin,
  wantsLogin,
  type DoctorForm,
  type DoctorRow,
  type FormErrors,
  type LocationForm,
} from '../admin/doctors'

const GRACE_DAYS = readGraceDays(import.meta.env.VITE_ACCOUNT_GRACE_DAYS)

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; doctors: DoctorSummary[]; users: UserSummary[] }

// A row action waiting for the admin to confirm it.
type Pending = { action: 'disable' | 'enable'; row: DoctorRow & { status: { login: UserSummary } } }

// Turns an invite result into the success message, or throws so that "nothing was sent" shows as an error.
function sentMessage(result: InviteResult, name: string, lead = ''): string {
  if (!result.emailSent) throw new Error(`${lead}${result.problem ?? 'The invite wasn\u2019t sent.'}`)
  return `${lead}An invite was emailed to ${result.email}. ${name} sets their password from it within 48 hours.`
}

function messageOf(err: unknown, fallback: string): string {
  return err instanceof Error && err.message ? err.message : fallback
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
  const [locationFor, setLocationFor] = useState<string | null>(null)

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
                  ...newDoctorLocation(toHospitalLocation(form)),
                },
                authToken,
              )
              recordCreated = true
              if (!wantsLogin(form.email)) return `${name} is added. Use Invite on their row so they can sign in.`
              const lead = `${name} is added. `
              let result: InviteResult
              try {
                result = await inviteDoctor({ doctorId: id, name, email: form.email.trim() }, authToken)
              } catch (err) {
                throw new Error(`${lead}The invite failed: ${messageOf(err, 'unknown error')} Use Invite on their row to try again.`)
              }
              return sentMessage(result, name, lead)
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
                  loginOpen={loginFor === row.doctor.doctorID}
                  existingEmails={existingEmails}
                  onAsk={(action) => {
                    if (row.status.kind === 'active' || row.status.kind === 'invited' || row.status.kind === 'disabled') {
                      setNotice(null)
                      setPending({ action, row: { doctor: row.doctor, status: row.status } })
                    }
                  }}
                  onToggleLogin={(open) => setLoginFor(open ? row.doctor.doctorID : null)}
                  locationOpen={locationFor === row.doctor.doctorID}
                  onToggleLocation={(open) => setLocationFor(open ? row.doctor.doctorID : null)}
                  onSaveLocation={async (location) => {
                    const ok = await run(async (authToken) => {
                      await setHospitalLocation(row.doctor.doctorID, location, authToken)
                      return `Hospital location saved for ${row.doctor.name}.`
                    })
                    if (ok) setLocationFor(null)
                  }}
                  onInvite={async (email) => {
                    const ok = await run(async (authToken) => {
                      const invite = { doctorId: row.doctor.doctorID, name: row.doctor.name, email }
                      return sentMessage(await inviteDoctor(invite, authToken), row.doctor.name)
                    })
                    // Close either way: if only the email failed, the row now offers Resend invite.
                    setLoginFor(null)
                    return ok
                  }}
                  onResend={(userId) => run(async (authToken) => sentMessage(await resendInvite(userId, authToken), row.doctor.name))}
                />
              ))}
            </tbody>
          </table>
        </div>
      )}

      <p className="api-note">
        <strong>API:</strong> GET /Doctors/GetAllDoctorsAsync, GET /Auth/UsersAsync, POST /Doctors/CreateDoctorRecordAsync, POST
        /Auth/InviteDoctorAsync and /Auth/&#123;id&#125;/ResendInviteAsync for the login, POST /Auth/&#123;id&#125;/DisableAsync and
        EnableAsync. Removed doctors are deleted {GRACE_DAYS} days after removal.
      </p>
    </section>
  )
}

function DoctorTableRow({
  row,
  busy,
  loginOpen,
  existingEmails,
  onAsk,
  onToggleLogin,
  onInvite,
  onResend,
  locationOpen,
  onToggleLocation,
  onSaveLocation,
}: Readonly<{
  row: DoctorRow
  busy: boolean
  loginOpen: boolean
  existingEmails: ReadonlySet<string>
  onAsk: (action: 'disable' | 'enable') => void
  onToggleLogin: (open: boolean) => void
  onInvite: (email: string) => Promise<boolean>
  onResend: (userId: string) => Promise<boolean>
  locationOpen: boolean
  onToggleLocation: (open: boolean) => void
  onSaveLocation: (location: HospitalLocation) => Promise<void>
}>) {
  const { doctor, status } = row
  // The invite form also corrects the email of a login that hasn't been accepted yet.
  const canInvite = status.kind === 'no-login' || status.kind === 'invited'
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
          {status.kind === 'invited' && <span className="pill pill-muted">Invited, no password yet</span>}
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
            {status.kind !== 'removed' && !locationOpen && (
              <button type="button" className="btn btn-row" onClick={() => onToggleLocation(true)} disabled={busy}>
                Location
              </button>
            )}
            {status.kind === 'invited' && (
              <>
                <button type="button" className="btn btn-soft" onClick={() => onResend(status.login.id)} disabled={busy}>
                  Resend invite
                </button>
                <button type="button" className="btn btn-row" onClick={() => onToggleLogin(true)} disabled={busy}>
                  Change email
                </button>
              </>
            )}
            {(status.kind === 'active' || status.kind === 'invited') && (
              <button type="button" className="btn btn-row" onClick={() => onAsk('disable')} disabled={busy}>
                Remove
              </button>
            )}
            {status.kind === 'disabled' && (
              <button type="button" className="btn btn-row" onClick={() => onAsk('enable')} disabled={busy}>
                Reactivate
              </button>
            )}
            {status.kind === 'no-login' && !loginOpen && (
              <button type="button" className="btn btn-row" onClick={() => onToggleLogin(true)} disabled={busy}>
                Invite
              </button>
            )}
          </div>
        </td>
      </tr>
      {locationOpen && (
        <tr className="row-form">
          <td colSpan={5}>
            <LocationEditor doctor={doctor} busy={busy} onCancel={() => onToggleLocation(false)} onSubmit={onSaveLocation} />
          </td>
        </tr>
      )}
      {loginOpen && canInvite && (
        <tr className="row-form">
          <td colSpan={5}>
            <InviteForm
              doctorName={doctor.name}
              busy={busy}
              existingEmails={existingEmails}
              onCancel={() => onToggleLogin(false)}
              onSubmit={onInvite}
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

function newDoctorLocation({ latitude, longitude, city, pinCode }: HospitalLocation) {
  return { hospitalLatitude: latitude, hospitalLongitude: longitude, hospitalCity: city, hospitalPinCode: pinCode }
}

function LocationFields({
  form,
  errors,
  onChange,
}: Readonly<{
  form: LocationForm
  errors: FormErrors
  onChange: (key: keyof LocationForm, value: string) => void
}>) {
  const field = (key: keyof LocationForm) => ({
    id: `hospital-${key}`,
    value: form[key],
    'aria-invalid': errors[key] ? true : undefined,
    'aria-describedby': errors[key] ? `hospital-${key}-error` : undefined,
    onChange: (e: { target: { value: string } }) => onChange(key, e.target.value),
  })
  return (
    <>
      <label htmlFor="hospital-coordinates" className="span-2">
        Map coordinates{' '}
        <input {...field('coordinates')} autoComplete="off" placeholder="30.7333, 76.7794" />
        <FieldError id="hospital-coordinates-error" message={errors.coordinates} />
      </label>
      <label htmlFor="hospital-city">
        City{' '}
        <input {...field('city')} maxLength={50} autoComplete="off" />
        <FieldError id="hospital-city-error" message={errors.city} />
      </label>
      <label htmlFor="hospital-pinCode">
        PIN code{' '}
        <input {...field('pinCode')} maxLength={6} inputMode="numeric" autoComplete="off" />
        <FieldError id="hospital-pinCode-error" message={errors.pinCode} />
      </label>
    </>
  )
}

function LocationEditor({
  doctor,
  busy,
  onCancel,
  onSubmit,
}: Readonly<{
  doctor: DoctorSummary
  busy: boolean
  onCancel: () => void
  onSubmit: (location: HospitalLocation) => Promise<void>
}>) {
  const [form, setForm] = useState<LocationForm>(() => locationFormOf(doctor))
  const [errors, setErrors] = useState<FormErrors>({})

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const found = validateLocation(form)
    setErrors(found)
    if (Object.keys(found).length === 0) await onSubmit(toHospitalLocation(form))
  }

  return (
    <form className="inline-form" onSubmit={submit} noValidate aria-label={`Hospital location for ${doctor.name}`}>
      <div className="form-grid">
        <LocationFields form={form} errors={errors} onChange={(key, value) => setForm((f) => ({ ...f, [key]: value }))} />
      </div>
      <div className="form-actions">
        <button type="button" className="btn btn-outline" onClick={onCancel} disabled={busy}>
          Cancel
        </button>
        <button type="submit" className="btn btn-primary btn-sm" disabled={busy}>
          {busy ? 'Saving\u2026' : 'Save location'}
        </button>
      </div>
    </form>
  )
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
          Hospital location <span className="muted">(optional; lists the nearest doctors first)</span>
        </legend>
        <LocationFields form={form} errors={errors} onChange={(key, value) => setForm((f) => ({ ...f, [key]: value }))} />
      </fieldset>

      <fieldset className="form-grid">
        <legend>
          Login <span className="muted">(optional; you can invite them later)</span>
        </legend>
        <label htmlFor="doctor-email" className="span-2">
          Email{' '}
          <input {...field('email')} type="email" maxLength={100} autoComplete="off" />
          <FieldError id="doctor-email-error" message={errors.email} />
        </label>
        <p className="muted span-2">We email them a link to set their own password. It works once and expires in 48 hours.</p>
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

function InviteForm({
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
  onSubmit: (email: string) => Promise<boolean>
}>) {
  const [email, setEmail] = useState('')
  const [errors, setErrors] = useState<FormErrors>({})

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const found = validateLogin(email, existingEmails)
    setErrors(found)
    if (Object.keys(found).length === 0) await onSubmit(email.trim())
  }

  return (
    <form className="inline-form" onSubmit={submit} noValidate aria-label={`Invite ${doctorName}`}>
      <label htmlFor="login-email">
        Email for {doctorName}
        <input
          id="login-email"
          type="email"
          maxLength={100}
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          autoComplete="off"
          aria-invalid={errors.email ? true : undefined}
          aria-describedby={errors.email ? 'login-email-error' : undefined}
        />
        <FieldError id="login-email-error" message={errors.email} />
      </label>
      <div className="form-actions">
        <button type="button" className="btn btn-outline" onClick={onCancel} disabled={busy}>
          Cancel
        </button>
        <button type="submit" className="btn btn-primary btn-sm" disabled={busy}>
          {busy ? 'Sending\u2026' : 'Send invite'}
        </button>
      </div>
    </form>
  )
}
