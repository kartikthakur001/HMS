import { useCallback, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { assignRole, listDoctors, listUsers, setAccountEnabled, type UserSummary } from '../api/client'
import { listPatients } from '../api/patients'
import { linkableRecords, type RecordOption } from '../admin/roles'
import { useAuth } from '../auth/useAuth'
import { HOME_BY_ROLE } from '../auth/session'
import { Confirm, ErrorText, Loaded, PageHead } from '../shared/ui'
import { useAction } from '../shared/useAction'
import { messageOf, useLoad } from '../shared/useLoad'

type RoleChange = Parameters<typeof assignRole>[1]

export function AdminUsers() {
  const { session, startImpersonation } = useAuth()
  const navigate = useNavigate()
  const token = session?.token ?? ''
  const load = useCallback(async () => {
    const [users, doctors, patients] = await Promise.all([listUsers(token), listDoctors(token), listPatients(token)])
    return {
      users,
      doctors: doctors.map((d): RecordOption => ({ id: d.doctorID, name: d.name })),
      patients: patients.map((p): RecordOption => ({ id: p.patientId, name: p.name ?? 'No name' })),
    }
  }, [token])
  const { state, reload } = useLoad(load, 'Could not load users')
  const { busy, notice, error, run, clear } = useAction(reload)
  const [editing, setEditing] = useState<UserSummary | null>(null)
  const [disabling, setDisabling] = useState<UserSummary | null>(null)
  const [actAsError, setActAsError] = useState<string | null>(null)

  const actAs = async (user: UserSummary) => {
    setActAsError(null)
    try {
      const next = await startImpersonation(user.id)
      navigate(HOME_BY_ROLE[next.role], { replace: true })
    } catch (err) {
      setActAsError(messageOf(err, 'Could not start the session'))
    }
  }

  const setEnabled = async (user: UserSummary, enabled: boolean) => {
    await run(async () => {
      await setAccountEnabled(user.id, enabled, token)
      return `${user.name} is ${enabled ? 'active again' : 'disabled'}`
    })
    setDisabling(null)
  }

  const saveRole = async (user: UserSummary, change: RoleChange) => {
    const saved = await run(async () => {
      await assignRole(user.id, change, token)
      return `${user.name} is now a ${change.role.toLowerCase()}`
    })
    if (saved) setEditing(null)
  }

  const open = (edit: UserSummary | null, disable: UserSummary | null) => {
    clear()
    setEditing(edit)
    setDisabling(disable)
  }

  return (
    <section className="page">
      <PageHead title="Users and roles" notice={notice} />
      <ErrorText message={error ?? actAsError} />
      {disabling && (
        <Confirm
          question={`Disable ${disabling.name}?`}
          detail="They can’t sign in. After the grace period their personal details are deleted permanently."
          confirmLabel="Disable"
          busy={busy}
          onConfirm={() => setEnabled(disabling, false)}
          onCancel={() => setDisabling(null)}
        />
      )}
      <Loaded state={state}>
        {({ users, doctors, patients }) => (
          <>
            {editing && (
              <RoleForm
                key={editing.id}
                user={editing}
                doctors={linkableRecords(doctors, users, 'Doctor', editing.id)}
                patients={linkableRecords(patients, users, 'Patient', editing.id)}
                busy={busy}
                onCancel={() => setEditing(null)}
                onSave={(change) => saveRole(editing, change)}
              />
            )}
            <div className="table-wrap">
              <table className="table table-cards">
                <thead>
                  <tr>
                    <th scope="col">Name</th>
                    <th scope="col">Email</th>
                    <th scope="col">Role</th>
                    <th scope="col">Status</th>
                    <th scope="col">
                      <span className="sr-only">Actions</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {users.map((user) => (
                    <tr key={user.id}>
                      <td className="cell-primary">{user.name}</td>
                      <td data-label="Email">{user.email}</td>
                      <td data-label="Role">{user.role}</td>
                      <td data-label="Status">{user.disabledAt ? `Disabled since ${new Date(user.disabledAt).toLocaleDateString()}` : 'Active'}</td>
                      <td className="cell-actions">
                        {user.role !== 'Admin' && (
                          <div className="row-actions">
                            {user.disabledAt ? (
                              <button type="button" className="btn btn-row" disabled={busy} onClick={() => setEnabled(user, true)}>
                                Enable
                              </button>
                            ) : (
                              <>
                                <button type="button" className="btn btn-row" disabled={busy} onClick={() => open(user, null)}>
                                  Change role
                                </button>
                                <button type="button" className="btn btn-row" disabled={busy} onClick={() => open(null, user)}>
                                  Disable
                                </button>
                                <button type="button" className="btn btn-soft" onClick={() => actAs(user)}>
                                  Impersonate
                                </button>
                              </>
                            )}
                          </div>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
      </Loaded>
    </section>
  )
}

function RoleForm({
  user,
  doctors,
  patients,
  busy,
  onCancel,
  onSave,
}: Readonly<{
  user: UserSummary
  doctors: RecordOption[]
  patients: RecordOption[]
  busy: boolean
  onCancel: () => void
  onSave: (change: RoleChange) => Promise<void>
}>) {
  const [role, setRole] = useState<'Doctor' | 'Patient'>(user.role === 'Doctor' ? 'Doctor' : 'Patient')
  const [recordId, setRecordId] = useState((user.role === 'Doctor' ? user.doctorId : user.patientId) ?? '')
  const records = role === 'Doctor' ? doctors : patients
  // A doctor login must have a record; a patient login may go without one.
  const ready = role === 'Patient' || records.some((r) => r.id === recordId)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    await onSave(role === 'Doctor' ? { role, doctorId: recordId } : { role, patientId: recordId || null })
  }

  return (
    <form className="card form-card" onSubmit={submit}>
      <h2>Change role of {user.name}</h2>
      <div className="form-grid">
        <label htmlFor="role">
          <span>Role</span>
          <select
            id="role"
            value={role}
            onChange={(e) => {
              setRole(e.target.value as 'Doctor' | 'Patient')
              setRecordId('')
            }}
          >
            <option value="Patient">Patient</option>
            <option value="Doctor">Doctor</option>
          </select>
        </label>
        <label htmlFor="record">
          <span>{role} record</span>
          <select id="record" value={recordId} onChange={(e) => setRecordId(e.target.value)}>
            <option value="">{role === 'Doctor' ? 'Choose a record' : 'No record'}</option>
            {records.map((r) => (
              <option key={r.id} value={r.id}>
                {r.name}
              </option>
            ))}
          </select>
        </label>
      </div>
      <div className="form-actions">
        <button type="button" className="btn btn-outline" onClick={onCancel} disabled={busy}>
          Cancel
        </button>
        <button type="submit" className="btn btn-primary" disabled={busy || !ready}>
          {busy ? 'Saving…' : 'Save role'}
        </button>
      </div>
    </form>
  )
}
