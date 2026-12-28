// Patient sign-up form rules and error messages. Kept free of React and of the API client so Node's test runner can
// load it directly (npm test). The rules mirror RegisterPatientCommandValidator on the API, which stays the authority.

export type Gender = 'male' | 'female'

export interface SignUpForm {
  name: string
  email: string
  password: string
  confirmPassword: string
  dateOfBirth: string // yyyy-mm-dd, as an <input type="date"> gives it
  gender: Gender | ''
  contactNumber: string
}

// The body POST /Auth/SignUpPatientAsync takes. There is no role: the API only ever makes a Patient.
export interface SignUpRequest {
  name: string
  email: string
  password: string
  dateOfBirth: string
  gender: Gender
  contactNumber: string
}

export type SignUpErrors = Partial<Record<keyof SignUpForm, string>>

export const EMPTY_SIGNUP: SignUpForm = {
  name: '',
  email: '',
  password: '',
  confirmPassword: '',
  dateOfBirth: '',
  gender: '',
  contactNumber: '',
}

export const MAX_NAME_LENGTH = 20
export const MIN_PASSWORD_LENGTH = 7
export const MAX_PASSWORD_LENGTH = 128
const MAX_AGE_YEARS = 130
// Deliberately loose: one @, something on each side, a dot in the domain. The API runs the strict check.
// Domain labels exclude '.', so each character can match in only one place and the check stays linear.
const EMAIL = /^[^\s@]+@[^\s@.]+(?:\.[^\s@.]+)+$/
const ISO_DATE = /^\d{4}-\d{2}-\d{2}$/

// today is yyyy-mm-dd; passed in so tests don't depend on the clock.
export function validateSignUp(form: SignUpForm, today: string): SignUpErrors {
  const errors: SignUpErrors = {}
  const name = form.name.trim()
  if (!name) errors.name = 'Enter your name.'
  else if (name.length > MAX_NAME_LENGTH) errors.name = `Name must be ${MAX_NAME_LENGTH} characters or fewer.`

  const email = form.email.trim()
  if (!email) errors.email = 'Enter your email.'
  else if (email.length > 100 || !EMAIL.test(email)) errors.email = 'Enter a valid email address.'

  if (form.password.length < MIN_PASSWORD_LENGTH) errors.password = `Password must be at least ${MIN_PASSWORD_LENGTH} characters.`
  else if (form.password.length > MAX_PASSWORD_LENGTH) errors.password = `Password must be ${MAX_PASSWORD_LENGTH} characters or fewer.`
  if (form.confirmPassword !== form.password) errors.confirmPassword = 'Passwords don\u2019t match.'

  if (!ISO_DATE.test(form.dateOfBirth)) errors.dateOfBirth = 'Enter your date of birth.'
  else if (form.dateOfBirth > today) errors.dateOfBirth = 'Date of birth can\u2019t be in the future.'
  else if (form.dateOfBirth < yearsBefore(today, MAX_AGE_YEARS)) errors.dateOfBirth = 'Enter a real date of birth.'

  if (form.gender !== 'male' && form.gender !== 'female') errors.gender = 'Choose male or female.'

  if (!/^\d{10}$/.test(normalisePhone(form.contactNumber))) errors.contactNumber = 'Enter a 10-digit phone number.'

  return errors
}

export function toSignUpRequest(form: SignUpForm): SignUpRequest {
  if (form.gender === '') throw new TypeError('Validate the form before sending it')
  return {
    name: form.name.trim(),
    email: form.email.trim().toLowerCase(),
    password: form.password,
    dateOfBirth: form.dateOfBirth,
    gender: form.gender,
    contactNumber: normalisePhone(form.contactNumber),
  }
}

// One sentence for a refused sign-up. 400 is a ValidationProblemDetails ({ errors: { Field: [msg] } }),
// 409 a ProblemDetails whose title is the API's generic "email can't be used" message, 429 the rate limit.
export function signUpErrorMessage(status: number, body: string): string {
  if (status === 429) return 'Too many sign-ups from this network. Try again in 15 minutes.'
  if (status === 400 || status === 409) {
    const fromBody = problemMessage(body)
    if (fromBody) return fromBody
    if (status === 409) return 'This email can\u2019t be used to sign up. If you already have an account, sign in instead.'
    return 'Some details weren\u2019t accepted. Check the form and try again.'
  }
  return 'Sign-up didn\u2019t go through. Try again in a moment.'
}

function problemMessage(body: string): string | null {
  try {
    const parsed: unknown = JSON.parse(body)
    if (!parsed || typeof parsed !== 'object') return null
    const problem = parsed as { errors?: Record<string, unknown>; title?: unknown }
    const messages = Object.values(problem.errors ?? {})
      .flatMap((value) => (Array.isArray(value) ? value : [value]))
      .filter((value): value is string => typeof value === 'string' && value.length > 0)
    if (messages.length > 0) return messages.join(' ')
    return typeof problem.title === 'string' && problem.title ? problem.title : null
  } catch {
    return null
  }
}

// Accepts 98765 43210, 98765-43210 or (987) 654-3210 and sends the 10 digits, which the API's pattern accepts.
export function normalisePhone(value: string): string {
  return value.replaceAll(/[\s()-]/g, '')
}

function yearsBefore(isoDate: string, years: number): string {
  const year = Number(isoDate.slice(0, 4)) - years
  return `${String(year).padStart(4, '0')}${isoDate.slice(4)}`
}

export function todayIso(now = new Date()): string {
  const local = new Date(now.getTime() - now.getTimezoneOffset() * 60_000)
  return local.toISOString().slice(0, 10)
}
