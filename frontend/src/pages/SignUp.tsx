import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { HOME_BY_ROLE } from '../auth/session'
import { EMPTY_SIGNUP, MAX_NAME_LENGTH, MIN_PASSWORD_LENGTH, toSignUpRequest, todayIso, validateSignUp, type SignUpErrors, type SignUpForm } from '../auth/signupForm'
import { Logo } from '../shared/Logo'

// Patient sign-up. Doctors don't sign up here: the admin adds them, which is the check that they really are doctors.
export function SignUp() {
  const { session, signUp } = useAuth()
  const navigate = useNavigate()
  const [form, setForm] = useState<SignUpForm>(EMPTY_SIGNUP)
  const [errors, setErrors] = useState<SignUpErrors>({})
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const today = todayIso()

  if (session) return <Navigate to={HOME_BY_ROLE[session.role]} replace />

  const set = <K extends keyof SignUpForm>(key: K, value: SignUpForm[K]) => setForm((current) => ({ ...current, [key]: value }))

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const found = validateSignUp(form, today)
    setErrors(found)
    setError(null)
    if (Object.keys(found).length > 0) return

    setBusy(true)
    try {
      const next = await signUp(toSignUpRequest(form))
      navigate(HOME_BY_ROLE[next.role], { replace: true })
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Can\u2019t reach the server. Check your connection and try again.')
    } finally {
      setBusy(false)
    }
  }

  const fieldError = (key: keyof SignUpForm) =>
    errors[key] ? (
      <span className="field-error" id={`${key}-error`}>
        {errors[key]}
      </span>
    ) : null
  const describedBy = (key: keyof SignUpForm) => (errors[key] ? `${key}-error` : undefined)

  return (
    <div className="login-page">
      <form className="card login-card" onSubmit={submit} noValidate>
        <div className="brand">
          <Logo />
          <span>HMS</span>
        </div>
        <div>
          <h1>Create a patient account</h1>
          <p className="muted">Book appointments and see your records. Doctors are added by the hospital admin.</p>
        </div>
        <label>
          Full name{' '}
          <input autoComplete="name" maxLength={MAX_NAME_LENGTH} required value={form.name} aria-invalid={!!errors.name} aria-describedby={describedBy('name')} onChange={(e) => set('name', e.target.value)} />
          {fieldError('name')}
        </label>
        <label>
          Email{' '}
          <input type="email" autoComplete="email" required value={form.email} aria-invalid={!!errors.email} aria-describedby={describedBy('email')} onChange={(e) => set('email', e.target.value)} />
          {fieldError('email')}
        </label>
        <label>
          Password{' '}
          <input type="password" autoComplete="new-password" minLength={MIN_PASSWORD_LENGTH} required value={form.password} aria-invalid={!!errors.password} aria-describedby={describedBy('password')} onChange={(e) => set('password', e.target.value)} />
          {fieldError('password')}
        </label>
        <label>
          Confirm password{' '}
          <input type="password" autoComplete="new-password" required value={form.confirmPassword} aria-invalid={!!errors.confirmPassword} aria-describedby={describedBy('confirmPassword')} onChange={(e) => set('confirmPassword', e.target.value)} />
          {fieldError('confirmPassword')}
        </label>
        <div className="form-row">
          <label>
            Date of birth{' '}
            <input type="date" max={today} required value={form.dateOfBirth} aria-invalid={!!errors.dateOfBirth} aria-describedby={describedBy('dateOfBirth')} onChange={(e) => set('dateOfBirth', e.target.value)} />
            {fieldError('dateOfBirth')}
          </label>
          <label>
            Gender{' '}
            <select required value={form.gender} aria-invalid={!!errors.gender} aria-describedby={describedBy('gender')} onChange={(e) => set('gender', e.target.value as SignUpForm['gender'])}>
              <option value="">Choose…</option>
              <option value="female">Female</option>
              <option value="male">Male</option>
            </select>
            {fieldError('gender')}
          </label>
        </div>
        <label>
          Phone number{' '}
          <input type="tel" autoComplete="tel-national" inputMode="tel" placeholder="98765 43210" required value={form.contactNumber} aria-invalid={!!errors.contactNumber} aria-describedby={describedBy('contactNumber')} onChange={(e) => set('contactNumber', e.target.value)} />
          {fieldError('contactNumber')}
        </label>
        {error && (
          <p className="error" role="alert">
            {error}
          </p>
        )}
        <button type="submit" className="btn btn-primary" disabled={busy}>
          {busy ? 'Creating your account…' : 'Create account'}
        </button>
        <p className="muted auth-switch">
          Already have an account? <Link to="/login">Sign in</Link>
        </p>
      </form>
    </div>
  )
}
