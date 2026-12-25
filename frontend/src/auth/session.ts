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

const ROLES: ReadonlySet<string> = new Set<Role>(['Patient', 'Doctor', 'Admin'])

function decodePayload(token: string): Record<string, unknown> {
  const part = token.split('.')[1]
  if (!part) throw new TypeError('Token is not a JWT')
  const base64 = part.replaceAll('-', '+').replaceAll('_', '/').padEnd(Math.ceil(part.length / 4) * 4, '=')
  const json = new TextDecoder().decode(Uint8Array.from(atob(base64), (c) => c.codePointAt(0) ?? 0))
  return JSON.parse(json) as Record<string, unknown>
}

function optionalString(value: unknown): string | undefined {
  return typeof value === 'string' && value.length > 0 ? value : undefined
}

export function sessionFromToken(token: string): Session {
  const claims = decodePayload(token)
  const role = claims.role
  if (typeof role !== 'string' || !ROLES.has(role)) {
    throw new TypeError('Token has no recognised role')
  }
  if (typeof claims.exp !== 'number') {
    throw new TypeError('Token has no expiry')
  }

  return {
    token,
    userId: optionalString(claims.Id) ?? '',
    userName: optionalString(claims.UserName) ?? '',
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
