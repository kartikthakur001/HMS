import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError, setPassword as submitNewPassword } from '../api/client'
import { readInviteToken, validateNewPassword, type NewPasswordErrors } from '../auth/inviteLink'
import { useAuth } from '../auth/useAuth'

function failureMessage(err: unknown): string {
  if (!(err instanceof ApiError)) return 'Can\u2019t reach the server. Check your connection and try again.'
  if (err.status === 429) return 'Too many tries from this network. Wait 15 minutes and try again.'
  return err.message
}

// Where an invited doctor lands from their email.
export function SetPassword() {
  const { logout } = useAuth()
  const [token] = useState(() => readInviteToken(globalThis.location.hash))
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [errors, setErrors] = useState<NewPasswordErrors>({})
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [done, setDone] = useState(false)

  // Keep the one-time token out of the address bar and browser history once it has been read.
  useEffect(() => {
    if (token) globalThis.history.replaceState(null, '', globalThis.location.pathname)
  }, [token])

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const found = validateNewPassword(password, confirmPassword)
    setErrors(found)
    setError(null)
    if (Object.keys(found).length > 0) return

    setBusy(true)
    try {
      await submitNewPassword(token, password)
      // Someone else may be signed in on this browser; the doctor should land on the sign-in form.
      logout()
      setDone(true)
    } catch (err) {
      setError(failureMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-page">
      <form className="card login-card" onSubmit={submit} noValidate>
        <div className="brand">
          <span className="logo" aria-hidden="true">+</span>
          <span>HMS</span>
        </div>
        <div>
          <h1>Set your password</h1>
          {done && <output>Your password is set.</output>}
          {!done && !token && <p className="muted">Open the link in your invite email. If it no longer works, ask your admin to send a new one.</p>}
          {!done && token && <p className="muted">You&rsquo;ll sign in with your email and this password.</p>}
        </div>
        {!done && token && (
          <>
            <label>
              New password{' '}
              <input type="password" autoComplete="new-password" required value={password} aria-invalid={!!errors.password} aria-describedby={errors.password ? 'password-error' : undefined} onChange={(e) => setPassword(e.target.value)} />
              {errors.password && (
                <span className="field-error" id="password-error">
                  {errors.password}
                </span>
              )}
            </label>
            <label>
              Confirm password{' '}
              <input type="password" autoComplete="new-password" required value={confirmPassword} aria-invalid={!!errors.confirmPassword} aria-describedby={errors.confirmPassword ? 'confirm-error' : undefined} onChange={(e) => setConfirmPassword(e.target.value)} />
              {errors.confirmPassword && (
                <span className="field-error" id="confirm-error">
                  {errors.confirmPassword}
                </span>
              )}
            </label>
            {error && (
              <p className="error" role="alert">
                {error}
              </p>
            )}
            <button type="submit" className="btn btn-primary" disabled={busy}>
              {busy ? 'Saving\u2026' : 'Set password'}
            </button>
          </>
        )}
        <p className="muted auth-switch">
          <Link to="/login">{done ? 'Sign in' : 'Back to sign in'}</Link>
        </p>
      </form>
    </div>
  )
}
