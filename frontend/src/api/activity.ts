import { getJson } from './client'

// Mirrors AuthenticationMicroservice.Entities.AuditEntry: one write made by the admin, directly or while impersonating.
export interface AuditEntry {
  id: string
  atUtc: string
  actorId: string | null
  impersonatedUserId: string | null
  method: string
  path: string
  statusCode: number
}

export function listActivity(token: string): Promise<AuditEntry[]> {
  return getJson<AuditEntry[]>('/Auth/ActivityAsync', token)
}
