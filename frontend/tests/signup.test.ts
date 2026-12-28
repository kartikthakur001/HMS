// Runs with Node's own test runner and type stripping (no extra packages): npm test
import assert from 'node:assert/strict'
import { test } from 'node:test'
import { EMPTY_SIGNUP, normalisePhone, signUpErrorMessage, toSignUpRequest, todayIso, validateSignUp, type SignUpForm } from '../src/auth/signupForm.ts'

const TODAY = '2026-12-27'
const valid: SignUpForm = {
  ...EMPTY_SIGNUP,
  name: '  Asha Rao ',
  email: ' Asha@Example.com ',
  password: 'correct horse',
  confirmPassword: 'correct horse',
  dateOfBirth: '1998-03-13',
  gender: 'female',
  contactNumber: '98765 43210',
}

test('a complete form passes', () => {
  assert.deepEqual(validateSignUp(valid, TODAY), {})
})

test('an empty form names every required field', () => {
  const errors = validateSignUp(EMPTY_SIGNUP, TODAY)
  assert.deepEqual(Object.keys(errors).sort(), ['contactNumber', 'dateOfBirth', 'email', 'gender', 'name', 'password'])
})

test('passwords follow the API rules: 7 to 128 characters', () => {
  assert.ok(validateSignUp({ ...valid, password: 'short', confirmPassword: 'short' }, TODAY).password)
  assert.equal(validateSignUp({ ...valid, password: 'seven77', confirmPassword: 'seven77' }, TODAY).password, undefined)
  const long = 'p'.repeat(129)
  assert.ok(validateSignUp({ ...valid, password: long, confirmPassword: long }, TODAY).password)
})

test('the two passwords must match', () => {
  assert.ok(validateSignUp({ ...valid, confirmPassword: 'something else' }, TODAY).confirmPassword)
})

test('a name longer than the patient record allows is refused', () => {
  assert.ok(validateSignUp({ ...valid, name: 'a'.repeat(21) }, TODAY).name)
})

test('the date of birth must be a real past date', () => {
  assert.ok(validateSignUp({ ...valid, dateOfBirth: '2027-01-01' }, TODAY).dateOfBirth)
  assert.ok(validateSignUp({ ...valid, dateOfBirth: '1890-01-01' }, TODAY).dateOfBirth)
  assert.equal(validateSignUp({ ...valid, dateOfBirth: TODAY }, TODAY).dateOfBirth, undefined)
})

test('phone numbers are accepted with spaces, dashes or brackets, as 10 digits', () => {
  assert.equal(normalisePhone('98765 43210'), '9876543210')
  assert.equal(normalisePhone('(987) 654-3210'), '9876543210')
  assert.ok(validateSignUp({ ...valid, contactNumber: '12345' }, TODAY).contactNumber)
  assert.ok(validateSignUp({ ...valid, contactNumber: '+91 98765 43210' }, TODAY).contactNumber)
})

test('the request is trimmed, the email lower-cased, and carries no role', () => {
  const request = toSignUpRequest(valid)
  assert.deepEqual(request, {
    name: 'Asha Rao',
    email: 'asha@example.com',
    password: 'correct horse',
    dateOfBirth: '1998-03-13',
    gender: 'female',
    contactNumber: '9876543210',
  })
  assert.equal('role' in request, false)
})

test('a 400 shows the API validation messages', () => {
  const body = JSON.stringify({ title: 'One or more validation errors occurred.', errors: { Email: ['Enter a valid email address.'], ContactNumber: ['Enter a 10-digit phone number.'] } })
  assert.equal(signUpErrorMessage(400, body), 'Enter a valid email address. Enter a 10-digit phone number.')
})

test('a 409 shows the generic message from the API', () => {
  const body = JSON.stringify({ status: 409, title: 'This email can\u2019t be used to sign up. If you already have an account, sign in instead.' })
  assert.match(signUpErrorMessage(409, body), /sign in instead/)
  assert.match(signUpErrorMessage(409, ''), /sign in instead/)
})

test('a 429 explains the rate limit and a 500 says nothing about the server', () => {
  assert.match(signUpErrorMessage(429, ''), /Too many sign-ups/)
  assert.equal(signUpErrorMessage(500, 'System.InvalidOperationException: stack trace'), 'Sign-up didn\u2019t go through. Try again in a moment.')
})

test('today is given as yyyy-mm-dd', () => {
  assert.match(todayIso(new Date(2026, 11, 27, 23, 30)), /^2026-12-27$/)
})

test('email check accepts ordinary addresses, refuses broken ones and stays fast on long input', () => {
  const emailError = (email: string) => validateSignUp({ ...valid, email }, TODAY).email
  for (const good of ['asha@example.com', 'asha.rao+hms@mail.example.co.in']) assert.equal(emailError(good), undefined, good)
  for (const bad of ['asha', 'asha@example', 'asha@example.', 'asha@.com', 'asha @example.com']) assert.ok(emailError(bad), bad)

  const started = performance.now()
  emailError(`a@${'.'.repeat(50_000)} `)
  assert.ok(performance.now() - started < 500)
})
