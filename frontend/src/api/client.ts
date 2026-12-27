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

async function send(path: string, init: RequestInit, token?: string): Promise<Response> {
  const headers = new Headers(init.headers)
  if (token) headers.set('Authorization', `Bearer ${token}`)
  if (init.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json')

  const response = await fetch(`${BASE_URL}${path}`, { ...init, headers })
  if (!response.ok) {
    const detail = (await response.text()).trim()
    throw new ApiError(response.status, detail || `Request failed with status ${response.status}`)
  }
  return response
}

// AuthController returns tokens as plain strings; ASP.NET may send them as text or as a JSON string.
async function readToken(response: Response): Promise<string> {
  const text = (await response.text()).trim()
  return text.startsWith('"') ? (JSON.parse(text) as string) : text
}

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
}

export function listUsers(token: string): Promise<UserSummary[]> {
  return getJson<UserSummary[]>('/Auth/UsersAsync', token)
}
