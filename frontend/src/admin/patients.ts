// Pure logic for the admin Patients screen: status per patient record, and how values are shown.

import type { UserSummary } from '../api/client'
import type { PatientSummary } from '../api/patients'

export type PatientStatus =
  | { kind: 'active'; login: UserSummary }
  | { kind: 'disabled'; login: UserSummary; disabledAt: Date; purgeAfter: Date }
  | { kind: 'no-login' }
  // Purged: the API wiped the personal details and deleted the login, keeping the clinical record.
  | { kind: 'removed' }

export interface PatientRow {
  patient: PatientSummary
  status: PatientStatus
}

const DAY_MS = 24 * 60 * 60 * 1000

// Name the purge writes over a removed patient (PatientMicroservice.Entities.Patient.AnonymizedName).
export const REMOVED_PATIENT_NAME = 'Removed patient'

// A patient's status comes from the login linked to the record (UserSummary.patientId), not from the record,
// and Disable/Enable take that login's id. If two logins point at one record, an active one wins, because the
// patient can still sign in.
export function buildPatientRows(patients: PatientSummary[], users: UserSummary[], graceDays: number): PatientRow[] {
  const loginByPatient = new Map<string, UserSummary>()
  for (const user of users) {
    if (user.role !== 'Patient' || !user.patientId) continue
    const key = user.patientId.toLowerCase()
    const current = loginByPatient.get(key)
    if (!current || current.disabledAt) loginByPatient.set(key, user)
  }

  return patients
    .map((patient): PatientRow => {
      const login = loginByPatient.get(patient.patientId.toLowerCase())
      if (!login && patient.name === REMOVED_PATIENT_NAME) return { patient, status: { kind: 'removed' } }
      if (!login) return { patient, status: { kind: 'no-login' } }
      if (!login.disabledAt) return { patient, status: { kind: 'active', login } }
      const disabledAt = new Date(login.disabledAt)
      return { patient, status: { kind: 'disabled', login, disabledAt, purgeAfter: new Date(disabledAt.getTime() + graceDays * DAY_MS) } }
    })
    .sort((a, b) => (a.patient.name ?? '').localeCompare(b.patient.name ?? ''))
}

// Patient logins that have no patient record can't appear in the list, so the screen says how many there are.
export function countLoginsWithoutRecord(users: UserSummary[]): number {
  return users.filter((user) => user.role === 'Patient' && !user.patientId).length
}

// The API sends a date with no time ("1986-08-14"). It is formatted in UTC so no time zone can move it a day.
// A purged record holds the default date, 0001-01-01, which means "no date".
export function formatDateOfBirth(value: string): string {
  if (!value || value.startsWith('0001-')) return '—'
  const date = new Date(`${value.slice(0, 10)}T00:00:00Z`)
  if (Number.isNaN(date.getTime())) return '—'
  return date.toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' })
}
