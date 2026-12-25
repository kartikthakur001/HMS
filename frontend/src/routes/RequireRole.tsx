import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from '../auth/useAuth'
import { HOME_BY_ROLE, type Role } from '../auth/session'

// Hides screens a role can't use. This is for the user experience only:
// the API enforces the same rules with [Authorize] roles and policies.
export function RequireRole({ role }: Readonly<{ role: Role }>) {
  const { session } = useAuth()
  const location = useLocation()

  if (!session) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (session.role !== role) return <Navigate to={HOME_BY_ROLE[session.role]} replace />
  return <Outlet />
}
