import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { HOME_BY_ROLE } from '../auth/session'

export function Login() {
  const { session, login } = useAuth()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  if (session) return <Navigate to={HOME_BY_ROLE[session.role]} replace />

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      const next = await login(email, password)
      navigate(HOME_BY_ROLE[next.role], { replace: true })
    } catch (err) {
      // Bad credentials and disabled accounts both come back as errors (today as HTTP 500, since the API has no
      // exception mapping yet). One message for both, so the form doesn't reveal which accounts exist.
      setError(err instanceof ApiError ? 'Email or password is wrong, or the account is disabled.' : 'Can\u2019t reach the server. Check that the API is running.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-page">
      <form className="card login-card" onSubmit={submit}>
        <div className="brand">
          <span className="logo" aria-hidden="true">+</span>
          <span>HMS</span>
        </div>
        <div>
          <h1>Sign in</h1>
          <p className="muted">One login for patients, doctors and admins. Your role decides what you see.</p>
        </div>
        <label>
          Email
          <input type="email" autoComplete="username" required value={email} onChange={(e) => setEmail(e.target.value)} />
        </label>
        <label>
          Password
          <input type="password" autoComplete="current-password" required value={password} onChange={(e) => setPassword(e.target.value)} />
        </label>
        {error && (
          <p className="error" role="alert">
            {error}
          </p>
        )}
        <button type="submit" className="btn btn-primary" disabled={busy}>
          {busy ? 'Signing in…' : 'Sign in'}
        </button>
        <p className="muted auth-switch">
          New patient? <Link to="/signup">Create an account</Link>
        </p>
      </form>
    </div>
  )
}
