import { getJson, send } from './client'

export interface MedicineLine {
  medicine: string
  dosageInstructions: string // enum name: OD, BD, TDS, SOS, HS
}

export interface Prescription {
  doctorId: string
  medicineDetails: MedicineLine[] | null
  dateIssued: string
}

export interface MedicalRecord {
  diagnosis: string
  treatment: string
  dateOfVisit: string
  testResults: string
}

// Mirrors PatientMicroservice.Entities.PatientDto. A patient holds one record and one prescription;
// saving a new one replaces the old.
export interface PatientRecord {
  patientId: string
  name: string | null
  dateOfBirth: string
  gender: string
  contactNumber: string | null
  email: string | null
  address: string | null
  emergencyContact: string | null
  bloodType: string
  allergies: string | null
  medicalHistory: string | null
  prescription: Prescription | null
  medicalRecord: MedicalRecord | null
}

export type PatientDetails = Pick<
  PatientRecord,
  'name' | 'dateOfBirth' | 'gender' | 'contactNumber' | 'email' | 'address' | 'emergencyContact' | 'bloodType' | 'allergies' | 'medicalHistory'
>

export function getPatient(id: string, token: string): Promise<PatientRecord> {
  return getJson<PatientRecord>(`/Patients/${encodeURIComponent(id)}/GetPatientDataByIdAsync`, token)
}

export async function updatePatient(id: string, details: PatientDetails, token: string): Promise<void> {
  const query = new URLSearchParams({ id })
  await send(`/Patients/UpdatePatientRegistrationAsync?${query}`, { method: 'PUT', body: JSON.stringify(details) }, token)
}

export async function addMedicalRecord(patientId: string, record: MedicalRecord, token: string): Promise<void> {
  await send('/Patients/AddMedicalRecordAsync', { method: 'PUT', body: JSON.stringify({ patientID: patientId, ...record }) }, token)
}

export interface NewPrescription {
  patientID: string
  doctorId: string
  dateIssued: string
  // The API reads the dosage as the enum's number.
  medicineDetails: { medicine: string; dosageInstructions: number }[]
}

export async function addPrescription(prescription: NewPrescription, token: string): Promise<void> {
  await send('/Patients/AddPrescriptionAsync', { method: 'PUT', body: JSON.stringify(prescription) }, token)
}
