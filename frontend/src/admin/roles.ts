import type { UserSummary } from '../api/client'

export interface RecordOption {
  id: string
  name: string
}

// A record can be linked to a login when no other login already uses it.
export function linkableRecords(records: RecordOption[], users: UserSummary[], kind: 'Doctor' | 'Patient', userId: string): RecordOption[] {
  const taken = new Set(
    users
      .filter((user) => user.id !== userId && user.role === kind)
      .map((user) => (kind === 'Doctor' ? user.doctorId : user.patientId)?.toLowerCase())
      .filter(Boolean),
  )
  return records.filter((record) => !taken.has(record.id.toLowerCase()))
}
