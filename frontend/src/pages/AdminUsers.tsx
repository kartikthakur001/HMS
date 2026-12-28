import { useCallback, useState } from 'react'
import { useNavigate } from 'react-router'
import { listUsers, setAccountEnabled, type UserSummary } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { HOME_BY_ROLE } from '../auth/session'
import { Confirm, ErrorText, Loaded, PageHead } from '../shared/ui'
import { useAction } from '../shared/useAction'
import { messageOf, useLoad } from '../shared/useLoad'

export function AdminUsers() {
  const { session, startImpersonation } = useAuth()
  const navigate = useNavigate()
  const token = session?.token ?? ''
  const load = useCallback(() => listUsers(token), [token])
  const { state, reload } = useLoad(load, 'Could not load users')
  const { busy, notice, error, run, clear } = useAction(reload)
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
        {(users) => (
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
                              <button
                                type="button"
                                className="btn btn-row"
                                disabled={busy}
                                onClick={() => {
                                  clear()
                                  setDisabling(user)
                                }}
                              >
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
        )}
      </Loaded>
    </section>
  )
}
