import { useCallback, useEffect, useMemo, useState } from 'react'
import { listUsers, setAccountEnabled, type UserSummary } from '../api/client'
import { listPatients, type PatientSummary } from '../api/patients'
import { useAuth } from '../auth/useAuth'
import { readGraceDays } from '../admin/doctors'
import { buildPatientRows, countLoginsWithoutRecord, formatDateOfBirth, type PatientRow } from '../admin/patients'

const GRACE_DAYS = readGraceDays(import.meta.env.VITE_ACCOUNT_GRACE_DAYS)

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; patients: PatientSummary[]; users: UserSummary[] }

// A row action waiting for the admin to confirm it.
type Pending = { action: 'disable' | 'enable'; name: string; loginId: string }

function messageOf(err: unknown, fallback: string): string {
  return err instanceof Error && err.message ? err.message : fallback
}

function formatDate(date: Date): string {
  return date.toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' })
}

export function AdminPatients() {
  const { session } = useAuth()
  const token = session?.token
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [notice, setNotice] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [pending, setPending] = useState<Pending | null>(null)

  const load = useCallback(async (authToken: string) => {
    const [patients, users] = await Promise.all([listPatients(authToken), listUsers(authToken)])
    setState({ kind: 'ready', patients, users })
  }, [])

  useEffect(() => {
    if (!token) return
    let cancelled = false
    Promise.all([listPatients(token), listUsers(token)])
      .then(([patients, users]) => !cancelled && setState({ kind: 'ready', patients, users }))
      .catch((err: unknown) => !cancelled && setState({ kind: 'error', message: messageOf(err, 'Could not load patients') }))
    return () => {
      cancelled = true
    }
  }, [token])

  const rows = useMemo(() => (state.kind === 'ready' ? buildPatientRows(state.patients, state.users, GRACE_DAYS) : []), [state])
  const unlisted = state.kind === 'ready' ? countLoginsWithoutRecord(state.users) : 0

  // Makes the change, then reloads both lists so statuses come from the API rather than local guesses.
  const confirmPending = async () => {
    if (!pending || !token || busy) return
    const { action, name, loginId } = pending
    setBusy(true)
    setActionError(null)
    setNotice(null)
    try {
      await setAccountEnabled(loginId, action === 'enable', token)
      setPending(null)
      setNotice(
        action === 'enable'
          ? `${name} is active again and can sign in.`
          : `${name} is removed and can’t sign in. Reactivate before ${formatDate(new Date(Date.now() + GRACE_DAYS * 86_400_000))} to keep their details.`,
      )
    } catch (err) {
      setActionError(messageOf(err, 'Something went wrong. Try again.'))
    } finally {
      try {
        await load(token)
      } catch (err) {
        setActionError(messageOf(err, 'Could not refresh the list'))
      }
      setBusy(false)
    }
  }

  const ask = (action: Pending['action'], row: PatientRow & { status: { login: UserSummary } }) => {
    setNotice(null)
    setActionError(null)
    setPending({ action, name: row.patient.name ?? 'this patient', loginId: row.status.login.id })
  }

  return (
    <section className="page">
      <div className="page-head">
        <h1>Patients</h1>
        {notice && (
          <span className="notice" role="status">
            {notice}
          </span>
        )}
      </div>

      {actionError && (
        <p className="error" role="alert">
          {actionError}
        </p>
      )}

      {pending && (
        <div className={pending.action === 'disable' ? 'confirm confirm-danger' : 'confirm'} role="alertdialog" aria-label="Confirm change">
          <span>
            {pending.action === 'disable' ? (
              <>
                <strong>Remove {pending.name}?</strong> Their login is disabled now. If you don&rsquo;t reactivate it within {GRACE_DAYS}{' '}
                days, their name, date of birth, phone, email, address and emergency contact are deleted permanently. Medical
                history and prescriptions stay, with no name on them.
              </>
            ) : (
              <>
                <strong>Reactivate {pending.name}?</strong> They can sign in again and the pending deletion is cancelled.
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

      {state.kind === 'loading' && <p className="muted">Loading patients…</p>}
      {state.kind === 'error' && (
        <p className="error" role="alert">
          {state.message}
        </p>
      )}
      {state.kind === 'ready' && rows.length === 0 && (
        <div className="card">
          <p>No patients yet.</p>
          <p className="muted">Patients appear here once they create an account.</p>
        </div>
      )}
      {state.kind === 'ready' && rows.length > 0 && (
        <div className="table-wrap">
          <table className="table table-cards">
            <thead>
              <tr>
                <th scope="col">Name</th>
                <th scope="col">Date of birth</th>
                <th scope="col">Phone</th>
                <th scope="col">Status</th>
                <th scope="col">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <PatientTableRow key={row.patient.patientId} row={row} busy={busy} onAsk={ask} />
              ))}
            </tbody>
          </table>
        </div>
      )}

      {unlisted > 0 && (
        <p className="muted">
          {unlisted === 1 ? '1 patient login has' : `${unlisted} patient logins have`} no patient record, so{' '}
          {unlisted === 1 ? 'it is' : 'they are'} only listed under Users and roles.
        </p>
      )}

      <p className="api-note">
        <strong>API:</strong> GET /Patients/GetAllPatientsDataAsync, GET /Auth/UsersAsync, POST /Auth/&#123;id&#125;/DisableAsync and
        EnableAsync. Removed patients are deleted {GRACE_DAYS} days after removal.
      </p>
    </section>
  )
}

function PatientTableRow({
  row,
  busy,
  onAsk,
}: Readonly<{
  row: PatientRow
  busy: boolean
  onAsk: (action: Pending['action'], row: PatientRow & { status: { login: UserSummary } }) => void
}>) {
  const { patient, status } = row
  return (
    <tr>
      <td className="cell-primary">
        <span className="strong">{patient.name ?? 'No name'}</span>
        {patient.email && <span className="sub">{patient.email}</span>}
      </td>
      <td data-label="Date of birth">{formatDateOfBirth(patient.dateOfBirth)}</td>
      <td data-label="Phone">{patient.contactNumber || '—'}</td>
      <td data-label="Status">
        {status.kind === 'active' && <span className="pill pill-ok">Active</span>}
        {status.kind === 'disabled' && (
          <span className="pill pill-bad" title={`Removed on ${formatDate(status.disabledAt)}`}>
            Removed, deleted after {formatDate(status.purgeAfter)}
          </span>
        )}
        {status.kind === 'no-login' && <span className="pill pill-muted">No login</span>}
        {status.kind === 'removed' && <span className="pill pill-muted">Deleted</span>}
      </td>
      <td className="cell-actions">
        <div className="row-actions">
          {status.kind === 'active' && (
            <button type="button" className="btn btn-row" onClick={() => onAsk('disable', { patient, status })} disabled={busy}>
              Remove
            </button>
          )}
          {status.kind === 'disabled' && (
            <button type="button" className="btn btn-row" onClick={() => onAsk('enable', { patient, status })} disabled={busy}>
              Reactivate
            </button>
          )}
        </div>
      </td>
    </tr>
  )
}
