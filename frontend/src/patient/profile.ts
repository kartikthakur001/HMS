import type { PatientDetails, PatientRecord } from '../api/records'

export const BLOOD_TYPES: Readonly<Record<string, string>> = {
  A_Positive: 'A+',
  A_Negative: 'A-',
  B_Positive: 'B+',
  B_Negative: 'B-',
  AB_Positive: 'AB+',
  AB_Negative: 'AB-',
  O_Positive: 'O+',
  O_Negative: 'O-',
}

export type DetailsForm = Record<keyof PatientDetails, string>
export type DetailsErrors = Partial<Record<keyof PatientDetails, string>>

export function formFrom(record: PatientRecord): DetailsForm {
  return {
    name: record.name ?? '',
    dateOfBirth: record.dateOfBirth,
    gender: record.gender,
    contactNumber: record.contactNumber ?? '',
    email: record.email ?? '',
    address: record.address ?? '',
    emergencyContact: record.emergencyContact ?? '',
    bloodType: record.bloodType in BLOOD_TYPES ? record.bloodType : '',
    allergies: record.allergies ?? '',
    medicalHistory: record.medicalHistory ?? '',
  }
}

// Mirrors UpsertPatientCommandValidator, which stays the authority.
const PHONE = /^\(?\d{3}\)?[-\s]?\d{3}[-\s]?\d{4}$/

export function validateDetails(form: DetailsForm): DetailsErrors {
  const errors: DetailsErrors = {}
  if (!form.name.trim()) errors.name = 'Enter your name.'
  else if (form.name.length > 20) errors.name = 'Name must be 20 characters or fewer.'
  if (!form.address.trim()) errors.address = 'Enter your address.'
  else if (form.address.length > 50) errors.address = 'Address must be 50 characters or fewer.'
  if (!PHONE.test(form.contactNumber)) errors.contactNumber = 'Enter a 10-digit phone number.'
  if (!PHONE.test(form.emergencyContact)) errors.emergencyContact = 'Enter a 10-digit phone number.'
  return errors
}
