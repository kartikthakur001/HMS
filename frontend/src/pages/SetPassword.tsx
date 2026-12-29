import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError, resetPassword, setPassword as acceptInvite } from '../api/client'
import { readLinkToken, validateNewPassword, type NewPasswordErrors } from '../auth/inviteLink'
import { useAuth } from '../auth/useAuth'
import { Logo } from '../shared/Logo'

function failureMessage(err: unknown): string {
  if (!(err instanceof ApiError)) return 'Can\u2019t reach the server. Check your connection and try again.'
  if (err.status === 429) return 'Too many tries from this network. Wait 15 minutes and try again.'
  return err.message
}

const LINKS = {
  invite: {
    submit: acceptInvite,
    title: 'Set your password',
    done: 'Your password is set.',
    noToken: 'Open the link in your invite email. If it no longer works, ask your admin to send a new one.',
  },
  reset: {
    submit: resetPassword,
    title: 'Choose a new password',
    done: 'Your password is changed, and you\u2019re signed out everywhere.',
    noToken: 'Open the link in your reset email, or ask for a new one.',
  },
}

// Where the link in an invite or reset email lands.
export function SetPassword({ link }: Readonly<{ link: keyof typeof LINKS }>) {
  const copy = LINKS[link]
  const { logout } = useAuth()
  const [token] = useState(() => readLinkToken(globalThis.location.hash))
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
      await copy.submit(token, password)
      // Someone else may be signed in on this browser; the owner of the link should land on the sign-in form.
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
          <Logo />
          <span>HMS</span>
        </div>
        <div>
          <h1>{copy.title}</h1>
          {done && <output>{copy.done}</output>}
          {!done && !token && <p className="muted">{copy.noToken}</p>}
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
        {link === 'reset' && !done && (
          <p className="muted auth-switch">
            <Link to="/forgot-password">Ask for a new link</Link>
          </p>
        )}
        <p className="muted auth-switch">
          <Link to="/login">{done ? 'Sign in' : 'Back to sign in'}</Link>
        </p>
      </form>
    </div>
  )
}
