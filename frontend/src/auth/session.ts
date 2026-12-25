// Reads the JWT issued by AuthController. Claim names mirror Common/Authorization/AppClaims.cs.
// Decoding here is for routing and display only: the API still validates every token.

export type Role = 'Patient' | 'Doctor' | 'Admin'

export interface Session {
  token: string
  userId: string
  userName: string
  role: Role
  patientId?: string
  doctorId?: string
  impersonatorId?: string
  expiresAt: number // epoch milliseconds
}

const ROLES: readonly Role[] = ['Patient', 'Doctor', 'Admin']

function decodePayload(token: string): Record<string, unknown> {
  const part = token.split('.')[1]
  if (!part) throw new Error('Token is not a JWT')
  const base64 = part.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(part.length / 4) * 4, '=')
  const json = new TextDecoder().decode(Uint8Array.from(atob(base64), (c) => c.charCodeAt(0)))
  return JSON.parse(json) as Record<string, unknown>
}

function optionalString(value: unknown): string | undefined {
  return typeof value === 'string' && value.length > 0 ? value : undefined
}

export function sessionFromToken(token: string): Session {
  const claims = decodePayload(token)
  const role = claims.role
  if (typeof role !== 'string' || !ROLES.includes(role as Role)) {
    throw new Error('Token has no recognised role')
  }
  if (typeof claims.exp !== 'number') {
    throw new Error('Token has no expiry')
  }

  return {
    token,
    userId: String(claims.Id ?? ''),
    userName: String(claims.UserName ?? ''),
    role: role as Role,
    patientId: optionalString(claims.PatientId),
    doctorId: optionalString(claims.DoctorId),
    impersonatorId: optionalString(claims.ImpersonatorId),
    expiresAt: claims.exp * 1000,
  }
}

export function isExpired(session: Session, now = Date.now()): boolean {
  return session.expiresAt <= now
}

export const HOME_BY_ROLE: Record<Role, string> = {
  Patient: '/patient',
  Doctor: '/doctor',
  Admin: '/admin',
}
