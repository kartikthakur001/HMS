import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { listUsers, type UserSummary } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { HOME_BY_ROLE } from '../auth/session'

type LoadState = { kind: 'loading' } | { kind: 'error'; message: string } | { kind: 'ready'; users: UserSummary[] }

export function AdminUsers() {
  const { session, startImpersonation } = useAuth()
  const navigate = useNavigate()
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [actionError, setActionError] = useState<string | null>(null)
  const token = session?.token

  useEffect(() => {
    if (!token) return
    let cancelled = false
    listUsers(token)
      .then((users) => !cancelled && setState({ kind: 'ready', users }))
      .catch((err: unknown) => !cancelled && setState({ kind: 'error', message: err instanceof Error ? err.message : 'Could not load users' }))
    return () => {
      cancelled = true
    }
  }, [token])

  const actAs = async (user: UserSummary) => {
    setActionError(null)
    try {
      const next = await startImpersonation(user.id)
      navigate(HOME_BY_ROLE[next.role], { replace: true })
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Could not start the session')
    }
  }

  return (
    <section className="page">
      <h1>Users and roles</h1>
      {actionError && (
        <p className="error" role="alert">
          {actionError}
        </p>
      )}
      {state.kind === 'loading' && <p className="muted">Loading users…</p>}
      {state.kind === 'error' && (
        <p className="error" role="alert">
          {state.message}
        </p>
      )}
      {state.kind === 'ready' && (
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
              {state.users.map((user) => (
                <tr key={user.id}>
                  <td className="cell-primary">{user.name}</td>
                  <td data-label="Email">{user.email}</td>
                  <td data-label="Role">{user.role}</td>
                  <td data-label="Status">{user.disabledAt ? `Disabled since ${new Date(user.disabledAt).toLocaleDateString()}` : 'Active'}</td>
                  <td className="cell-actions">
                    {user.role !== 'Admin' && !user.disabledAt && (
                      <button type="button" className="btn btn-soft" onClick={() => actAs(user)}>
                        Impersonate
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <p className="api-note">
        <strong>API:</strong> GET /Auth/UsersAsync, POST /Auth/&#123;id&#125;/ImpersonateAsync. Changing roles and disabling accounts come in the next PR.
      </p>
    </section>
  )
}
