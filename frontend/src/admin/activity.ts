// Turns a stored request ("POST /Auth/{id}/DisableAsync") into a sentence.

import type { AuditEntry } from '../api/activity'

// Actions on one account, where the id in the path names whose.
const ACCOUNT_ACTIONS: Readonly<Record<string, (name: string) => string>> = {
  RoleAsync: (name) => `Linked ${name} to a doctor record`,
  DisableAsync: (name) => `Disabled ${name}`,
  EnableAsync: (name) => `Re-enabled ${name}`,
  ImpersonateAsync: (name) => `Started acting as ${name}`,
}

const ACTIONS: Readonly<Record<string, string>> = {
  RegistorUserAsync: 'Created a login',
  CreateDoctorRecordAsync: 'Added a doctor record',
  UpdateDoctorAsync: 'Updated a doctor profile',
  AddSchedulesAsync: 'Added a schedule slot',
  UpdateSchedulesAsync: 'Changed a schedule slot',
  DeleteScheduleAsync: 'Removed a schedule slot',
  FixAppointmentAsync: 'Booked an appointment',
  UpdateAppointmentAsync: 'Updated an appointment',
  CancelAsync: 'Cancelled an appointment',
  DeleteAppointmentAsync: 'Deleted an appointment',
  RegisterPatientAsync: 'Created a patient record',
  UpdatePatientRegistrationAsync: 'Updated patient details',
  AddMedicalRecordAsync: 'Added a medical record',
  AddPrescriptionAsync: 'Added a prescription',
}

export function describeAction(entry: AuditEntry, nameOf: (userId: string) => string): string {
  const [area, second = '', third = ''] = entry.path.split('/').filter(Boolean)
  const account = area === 'Auth' ? ACCOUNT_ACTIONS[third] : undefined
  const action = account?.(nameOf(second)) ?? ACTIONS[third || second] ?? `${entry.method} ${entry.path}`
  return entry.statusCode >= 400 ? `${action} (refused, ${entry.statusCode})` : action
}

export function describeActor(entry: AuditEntry, nameOf: (userId: string) => string): string {
  const actor = entry.actorId ? nameOf(entry.actorId) : 'Unknown'
  return entry.impersonatedUserId ? `${actor} as ${nameOf(entry.impersonatedUserId)}` : actor
}

// The API's times are UTC; some serializers leave the Z off.
export function parseUtc(value: string): Date {
  return new Date(value.endsWith('Z') || value.includes('+') ? value : `${value}Z`)
}
