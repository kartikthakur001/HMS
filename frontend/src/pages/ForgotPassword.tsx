import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError, requestPasswordReset } from '../api/client'
import { Logo } from '../shared/Logo'

export function ForgotPassword() {
  const [email, setEmail] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [done, setDone] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await requestPasswordReset(email.trim())
      setDone(true)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Can\u2019t reach the server. Check your connection and try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-page">
      <form className="card login-card" onSubmit={submit}>
        <div className="brand">
          <Logo />
          <span>HMS</span>
        </div>
        <div>
          <h1>Forgot your password?</h1>
          {done ? (
            // Worded for both cases: the API doesn't say whether the email has an account.
            <output>
              If that email has an account, a reset link is on its way. It works for 1 hour. Nothing after a few minutes? Check your spam folder, then try again.
            </output>
          ) : (
            <p className="muted">Enter the email you sign in with and we&rsquo;ll send you a link. New doctors who never set a password should ask their admin for a new invite.</p>
          )}
        </div>
        {!done && (
          <>
            <label>
              Email{' '}
              <input type="email" autoComplete="username" required maxLength={100} value={email} onChange={(e) => setEmail(e.target.value)} />
            </label>
            {error && (
              <p className="error" role="alert">
                {error}
              </p>
            )}
            <button type="submit" className="btn btn-primary" disabled={busy}>
              {busy ? 'Sending\u2026' : 'Send reset link'}
            </button>
          </>
        )}
        <p className="muted auth-switch">
          <Link to="/login">Back to sign in</Link>
        </p>
      </form>
    </div>
  )
}
