import { useState, type FormEvent } from 'react'
import { ApiError } from '../api/client'
import { validateChangePassword, type ChangePasswordErrors } from '../auth/inviteLink'
import { useAuth } from '../auth/useAuth'
import { ErrorText, PageHead } from '../shared/ui'

const EMPTY = { currentPassword: '', password: '', confirmPassword: '' }

const FIELDS: { key: keyof typeof EMPTY; label: string; autoComplete: string }[] = [
  { key: 'currentPassword', label: 'Current password', autoComplete: 'current-password' },
  { key: 'password', label: 'New password', autoComplete: 'new-password' },
  { key: 'confirmPassword', label: 'Confirm new password', autoComplete: 'new-password' },
]

export function ChangePassword() {
  const { session, changePassword } = useAuth()
  const [form, setForm] = useState(EMPTY)
  const [errors, setErrors] = useState<ChangePasswordErrors>({})
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const found = validateChangePassword(form.currentPassword, form.password, form.confirmPassword)
    setErrors(found)
    setError(null)
    setNotice(null)
    if (Object.keys(found).length > 0) return

    setBusy(true)
    try {
      await changePassword(form.currentPassword, form.password)
      setForm(EMPTY)
      setNotice('Password changed. Your other devices are signed out.')
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Can\u2019t reach the server. Check your connection and try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="page">
      <PageHead title="Change password" notice={notice} />
      {session?.impersonatorId ? (
        <p className="muted">Only the owner of this account can change its password.</p>
      ) : (
        <>
          <ErrorText message={error} />
          <form className="card form-card" onSubmit={submit} noValidate>
            <div className="form-grid">
              {FIELDS.map(({ key, label, autoComplete }) => (
                <label key={key} htmlFor={`change-${key}`}>
                  <span>{label}</span>{' '}
                  <input
                    id={`change-${key}`}
                    type="password"
                    autoComplete={autoComplete}
                    value={form[key]}
                    aria-invalid={errors[key] ? true : undefined}
                    aria-describedby={errors[key] ? `change-${key}-error` : undefined}
                    onChange={(e) => setForm((current) => ({ ...current, [key]: e.target.value }))}
                  />
                  {errors[key] && (
                    <span className="field-error" id={`change-${key}-error`}>
                      {errors[key]}
                    </span>
                  )}
                </label>
              ))}
            </div>
            <div className="form-actions">
              <button type="submit" className="btn btn-primary" disabled={busy}>
                {busy ? 'Saving\u2026' : 'Change password'}
              </button>
            </div>
          </form>
        </>
      )}
    </section>
  )
}
