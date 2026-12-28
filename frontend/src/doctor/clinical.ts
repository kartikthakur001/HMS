import type { MedicalRecord, NewPrescription } from '../api/records'

// Numbers mirror Common.Enums.DosageInstruction.
export const DOSAGES = [
  { value: 1, label: 'OD (once a day)' },
  { value: 2, label: 'BD (twice a day)' },
  { value: 3, label: 'TDS (three times a day)' },
  { value: 4, label: 'SOS (as needed)' },
  { value: 5, label: 'HS (at bedtime)' },
] as const

export type MedicineRow = NewPrescription['medicineDetails'][number]

export function recordError(record: MedicalRecord): string | null {
  const complete = [record.diagnosis, record.treatment, record.testResults, record.dateOfVisit].every((v) => v.trim())
  return complete ? null : 'Fill in every field. Write "None" if there were no tests.'
}

export function medicinesError(rows: MedicineRow[]): string | null {
  if (rows.some((row) => !row.medicine.trim())) return 'Name every medicine.'
  const lines = rows.map((row) => `${row.medicine.trim().toLowerCase()}|${row.dosageInstructions}`)
  return new Set(lines).size === lines.length ? null : 'The same medicine and dosage is listed twice.'
}

export interface StatusStep {
  status: string
  label: string
}

// What a doctor can move an appointment to from where it is.
const NEXT_STEPS: Readonly<Record<string, StatusStep[]>> = {
  Booked: [{ status: 'Waiting', label: 'Check in' }, { status: 'Noshow', label: 'No-show' }],
  Waiting: [{ status: 'InConsultation', label: 'Start' }, { status: 'Noshow', label: 'No-show' }],
  InConsultation: [{ status: 'Gone', label: 'Complete' }],
}

export function nextSteps(status: string): StatusStep[] {
  return NEXT_STEPS[status] ?? []
}
