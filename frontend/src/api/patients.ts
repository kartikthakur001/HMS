import { getJson } from './client'

// The fields the admin list needs from PatientMicroservice.Entities.PatientDto. The API returns more
// (address, medical history and so on); the list deliberately doesn't use them.
export interface PatientSummary {
  patientId: string
  name: string | null
  dateOfBirth: string
  contactNumber: string | null
  email: string | null
}

// Admin sees every patient record. A doctor calling this only gets their own patients.
export function listPatients(token: string): Promise<PatientSummary[]> {
  return getJson<PatientSummary[]>('/Patients/GetAllPatientsDataAsync', token)
}
