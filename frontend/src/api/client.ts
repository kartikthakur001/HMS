// Thin fetch wrapper. Every call goes through here so the bearer token and error handling live in one place.

// Empty means same origin (the Vite dev proxy). A deployed build sets it to the API's https origin;
// trailing slashes are dropped because every path below starts with one.
export const BASE_URL = withoutTrailingSlashes(import.meta.env.VITE_API_BASE_URL ?? '')

function withoutTrailingSlashes(url: string): string {
  let end = url.length
  while (end > 0 && url[end - 1] === '/') end--
  return url.slice(0, end)
}

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

// Told when the API refuses a token: the account was disabled, or its password was changed on another device.
let onTokenRefused: (token: string) => void = () => {}

export function setTokenRefusedHandler(handler: (token: string) => void): void {
  onTokenRefused = handler
}

export async function send(path: string, init: RequestInit, token?: string): Promise<Response> {
  const headers = new Headers(init.headers)
  if (token) headers.set('Authorization', `Bearer ${token}`)
  if (init.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json')

  const response = await fetch(`${BASE_URL}${path}`, { ...init, headers })
  if (!response.ok) {
    if (response.status === 401 && token) onTokenRefused(token)
    throw new ApiError(response.status, readableError((await response.text()).trim(), response.status))
  }
  return response
}

// Turns an error body into one sentence. ASP.NET sends validation failures as ValidationProblemDetails
// ({ errors: { Field: ["message"] } }), refusals as ProblemDetails ({ title }) and controller BadRequest(...)
// as a plain string. An unhandled exception in production is a 500 with an empty body.
export function readableError(body: string, status: number): string {
  if (!body) return `Request failed with status ${status}`
  if (!body.startsWith('{') && !body.startsWith('"')) return body
  try {
    const parsed: unknown = JSON.parse(body)
    if (typeof parsed === 'string') return parsed
    if (parsed && typeof parsed === 'object') {
      const problem = parsed as { errors?: Record<string, unknown>; detail?: unknown; title?: unknown }
      const messages = Object.values(problem.errors ?? {})
        .flatMap((value) => (Array.isArray(value) ? value : [value]))
        .filter((value): value is string => typeof value === 'string')
      if (messages.length > 0) return messages.join(' ')
      if (typeof problem.detail === 'string' && problem.detail) return problem.detail
      if (typeof problem.title === 'string' && problem.title) return problem.title
    }
  } catch {
    // Not JSON after all: fall through to the raw text.
  }
  return body
}

// Some endpoints return a bare value (a Guid, a token) that ASP.NET may send as text or as a JSON string.
async function readJsonOrText(response: Response): Promise<string> {
  const text = (await response.text()).trim()
  return text.startsWith('"') ? (JSON.parse(text) as string) : text
}

async function sendJson<T>(method: 'POST' | 'PUT', path: string, body: unknown, token: string): Promise<T> {
  const response = await send(path, { method, body: body === undefined ? undefined : JSON.stringify(body) }, token)
  return (await response.json()) as T
}

// AuthController returns tokens as plain strings.
const readToken = readJsonOrText

export async function getJson<T>(path: string, token: string): Promise<T> {
  const response = await send(path, { method: 'GET' }, token)
  return (await response.json()) as T
}

export async function login(email: string, password: string): Promise<string> {
  const response = await send('/Auth/ValidateUserAsync', {
    method: 'POST',
    body: JSON.stringify({ email, password }),
  })
  return readToken(response)
}

export async function impersonate(userId: string, adminToken: string): Promise<string> {
  const response = await send(`/Auth/${encodeURIComponent(userId)}/ImpersonateAsync`, { method: 'POST' }, adminToken)
  return readToken(response)
}

export interface UserSummary {
  id: string
  name: string
  email: string
  role: string
  patientId: string | null
  doctorId: string | null
  disabledAt: string | null
  // Invited, with no password set yet.
  invitePending: boolean
}

export function listUsers(token: string): Promise<UserSummary[]> {
  return getJson<UserSummary[]>('/Auth/UsersAsync', token)
}

// Admin: disable (remove) or re-enable a doctor or patient login. A disabled login is purged with its record
// once it has stayed disabled for AccountRemoval:GraceDays on the API.
export function setAccountEnabled(userId: string, enabled: boolean, token: string): Promise<UserSummary> {
  const action = enabled ? 'EnableAsync' : 'DisableAsync'
  return sendJson<UserSummary>('POST', `/Auth/${encodeURIComponent(userId)}/${action}`, undefined, token)
}

// emailSent false means no link reached the doctor; problem says why.
export interface InviteResult {
  userId: string
  email: string
  emailSent: boolean
  problem: string | null
}

// Admin: create a doctor's login and email them a set-password link. For a login still waiting on its invite,
// this also corrects the email.
export function inviteDoctor(invite: { doctorId: string; name: string; email: string }, token: string): Promise<InviteResult> {
  return sendJson<InviteResult>('POST', '/Auth/InviteDoctorAsync', invite, token)
}

// Admin: send a new link, which voids the previous one.
export function resendInvite(userId: string, token: string): Promise<InviteResult> {
  return sendJson<InviteResult>('POST', `/Auth/${encodeURIComponent(userId)}/ResendInviteAsync`, undefined, token)
}

// Anonymous: the token from the invite email is the proof.
export async function setPassword(inviteToken: string, password: string): Promise<void> {
  await send('/Auth/SetPasswordAsync', { method: 'POST', body: JSON.stringify({ token: inviteToken, password }) })
}

// Anonymous. Succeeds whether or not the email has an account, so a success doesn't mean an email was sent.
export async function requestPasswordReset(email: string): Promise<void> {
  await send('/Auth/ForgotPasswordAsync', { method: 'POST', body: JSON.stringify({ email }) })
}

// Anonymous: the token from the reset email is the proof. Ends every session of the account.
export async function resetPassword(resetToken: string, password: string): Promise<void> {
  await send('/Auth/ResetPasswordAsync', { method: 'POST', body: JSON.stringify({ token: resetToken, password }) })
}

// Ends every session of the account, this one included, and returns the token to continue with.
export async function changePassword(currentPassword: string, newPassword: string, token: string): Promise<string> {
  const response = await send('/Auth/ChangePasswordAsync', { method: 'POST', body: JSON.stringify({ currentPassword, newPassword }) }, token)
  return readToken(response)
}

// Mirrors DoctorMicroservice.Entities.DoctorDto (specialization is the enum's name).
export interface DoctorSummary {
  doctorID: string
  name: string
  specialization: string
  licenseNumber: string
  contactInfo: string
  hospitalAffiliation: string
  hospitalLatitude?: number | null
  hospitalLongitude?: number | null
  hospitalCity?: string | null
  hospitalPinCode?: string | null
  schedules?: import('./schedule').Slot[] | null
  // Rupees; null until the doctor sets them.
  fee20Minutes?: number | null
  fee40Minutes?: number | null
  blockedTimes?: import('./schedule').BlockedTime[] | null
}

export interface HospitalLocation {
  latitude: number | null
  longitude: number | null
  city: string | null
  pinCode: string | null
}

// Admin: replaces where the doctor's hospital is. A null value is cleared.
export function setHospitalLocation(doctorId: string, location: HospitalLocation, token: string): Promise<boolean> {
  return sendJson<boolean>('PUT', `/Doctors/SetHospitalLocationAsync?id=${encodeURIComponent(doctorId)}`, location, token)
}

export interface NewDoctor {
  name: string
  specialization: string
  licenseNumber: string
  contactInfo: string
  hospitalAffiliation: string
  hospitalLatitude: number | null
  hospitalLongitude: number | null
  hospitalCity: string | null
  hospitalPinCode: string | null
}

// Admin sees every doctor, including those whose login is disabled.
export function listDoctors(token: string): Promise<DoctorSummary[]> {
  return getJson<DoctorSummary[]>('/Doctors/GetAllDoctorsAsync', token)
}

// Returns the new doctor record's id.
export async function createDoctor(doctor: NewDoctor, token: string): Promise<string> {
  const response = await send('/Doctors/CreateDoctorRecordAsync', { method: 'POST', body: JSON.stringify(doctor) }, token)
  return readJsonOrText(response)
}
