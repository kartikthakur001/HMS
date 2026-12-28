// Pure logic for the admin Doctors screen: form rules, status per doctor, and labels.
// The rules mirror the API's validators so the admin sees a problem before a request fails:
//   UpsertDoctorCommandValidator (doctor record) and RegistorUserCommandValidator (login).
// The API still validates everything; this only saves a round trip and gives clearer wording.

import type { DoctorSummary, HospitalLocation, UserSummary } from '../api/client'
import { parseCoordinates } from '../shared/geo.ts'

// Names of Common.Enums.Specialization, which the API parses case-insensitively.
export const SPECIALIZATIONS: ReadonlyArray<{ value: string; label: string }> = [
  { value: 'Cardiology', label: 'Cardiology' },
  { value: 'Neurology', label: 'Neurology' },
  { value: 'Dermatology', label: 'Dermatology' },
  { value: 'Pediatrics', label: 'Pediatrics' },
  { value: 'GeneralPractice', label: 'General practice' },
  { value: 'Psychiatry', label: 'Psychiatry' },
  { value: 'ObstetricsandGynecology', label: 'Obstetrics and gynecology' },
]

export function specializationLabel(value: string): string {
  return SPECIALIZATIONS.find((s) => s.value.toLowerCase() === value.toLowerCase())?.label ?? value
}

// The three optional inputs that say where a hospital is.
export interface LocationForm {
  coordinates: string
  city: string
  pinCode: string
}

export interface DoctorForm extends LocationForm {
  name: string
  specialization: string
  licenseNumber: string
  contactInfo: string
  hospitalAffiliation: string
  // Optional. Empty means "record only"; the doctor can be invited later from the list.
  email: string
}

export const EMPTY_FORM: DoctorForm = {
  name: '',
  specialization: '',
  licenseNumber: '',
  contactInfo: '',
  hospitalAffiliation: '',
  coordinates: '',
  city: '',
  pinCode: '',
  email: '',
}

export type FormErrors = Partial<Record<keyof DoctorForm, string>>

// Same pattern as the API: 10 digits, optionally (123) 456-7890 or 123-456-7890 or 123 456 7890.
const PHONE = /^\(?\d{3}\)?[-\s]?\d{3}[-\s]?\d{4}$/
// Deliberately loose; the API's EmailAddress rule only checks for one @ with text on both sides.
const EMAIL = /^[^\s@]+@[^\s@]+$/

export function wantsLogin(email: string): boolean {
  return email.trim() !== ''
}

// Invite email rules, shared by the Add doctor form and the invite form on a row. Matches InviteDoctorCommandValidator.
export function validateLogin(rawEmail: string, existingEmails: ReadonlySet<string>): FormErrors {
  const errors: FormErrors = {}
  const email = rawEmail.trim()
  if (!email) errors.email = 'Enter the email the doctor will sign in with.'
  else if (email.length > 100) errors.email = 'Email must be 100 characters or fewer.'
  else if (!EMAIL.test(email)) errors.email = 'Enter a valid email address.'
  else if (existingEmails.has(email.toLowerCase())) errors.email = 'Another login already uses this email.'
  return errors
}

export function validateLocation(form: LocationForm): Partial<Record<keyof LocationForm, string>> {
  const errors: Partial<Record<keyof LocationForm, string>> = {}
  if (form.coordinates.trim() && !parseCoordinates(form.coordinates)) errors.coordinates = 'Enter latitude, longitude, like 30.7333, 76.7794.'
  if (form.city.trim().length > 50) errors.city = 'City must be 50 characters or fewer.'
  if (form.pinCode.trim() && !/^\d{6}$/.test(form.pinCode.trim())) errors.pinCode = 'PIN code must be 6 digits.'
  return errors
}

// Call after validateLocation: an empty or unreadable value is saved as null.
export function toHospitalLocation(form: LocationForm): HospitalLocation {
  const point = parseCoordinates(form.coordinates)
  return {
    latitude: point?.latitude ?? null,
    longitude: point?.longitude ?? null,
    city: form.city.trim() || null,
    pinCode: form.pinCode.trim() || null,
  }
}

export function locationFormOf(doctor: DoctorSummary): LocationForm {
  const { hospitalLatitude: latitude, hospitalLongitude: longitude } = doctor
  return {
    coordinates: latitude == null || longitude == null ? '' : `${latitude}, ${longitude}`,
    city: doctor.hospitalCity ?? '',
    pinCode: doctor.hospitalPinCode ?? '',
  }
}

export function validateDoctorForm(form: DoctorForm, existingEmails: ReadonlySet<string>): FormErrors {
  const errors: FormErrors = { ...validateLocation(form) }
  const name = form.name.trim()
  if (!name) errors.name = 'Enter the doctor\u2019s name.'
  else if (name.length > 20) errors.name = 'Name must be 20 characters or fewer.'

  if (!SPECIALIZATIONS.some((s) => s.value === form.specialization)) errors.specialization = 'Pick a specialization.'

  const license = form.licenseNumber.trim()
  if (!license) errors.licenseNumber = 'Enter the licence number.'
  else if (license.length > 20) errors.licenseNumber = 'Licence number must be 20 characters or fewer.'

  if (!PHONE.test(normalisePhone(form.contactInfo))) errors.contactInfo = 'Enter a 10-digit phone number, like 98765 43210 without the country code.'

  const hospital = form.hospitalAffiliation.trim()
  if (!hospital) errors.hospitalAffiliation = 'Enter the hospital.'
  else if (hospital.length > 50) errors.hospitalAffiliation = 'Hospital must be 50 characters or fewer.'

  return wantsLogin(form.email) ? { ...errors, ...validateLogin(form.email, existingEmails) } : errors
}

// The API's phone pattern allows one space or dash between groups only; "98765 43210" is 5+5,
// so normalise any spacing to the 3-3-4 form it accepts.
export function normalisePhone(value: string): string {
  const digits = value.replace(/[^\d]/g, '')
  return digits.length === 10 ? `${digits.slice(0, 3)}-${digits.slice(3, 6)}-${digits.slice(6)}` : value.trim()
}

export type DoctorStatus =
  | { kind: 'active'; login: UserSummary }
  // Emailed a link, or waiting for one, and has no password yet.
  | { kind: 'invited'; login: UserSummary }
  | { kind: 'disabled'; login: UserSummary; disabledAt: Date; purgeAfter: Date }
  | { kind: 'no-login' }
  // Purged: the API wiped the name and deleted the login, keeping the record for past appointments.
  | { kind: 'removed' }

export interface DoctorRow {
  doctor: DoctorSummary
  status: DoctorStatus
}

const DAY_MS = 24 * 60 * 60 * 1000

// Name the purge writes over a removed doctor (DoctorMicroservice.Entities.Doctor.AnonymizedName).
export const REMOVED_DOCTOR_NAME = 'Removed doctor'

// A doctor's status comes from the login linked to its record (UserSummary.doctorId), not from the record.
// A record with no linked login can't sign in and can't be disabled, so the screen offers to create one.
export function buildRows(doctors: DoctorSummary[], users: UserSummary[], graceDays: number): DoctorRow[] {
  const loginByDoctor = new Map<string, UserSummary>()
  for (const user of users) {
    if (user.role === 'Doctor' && user.doctorId) loginByDoctor.set(user.doctorId.toLowerCase(), user)
  }

  return doctors
    .map((doctor): DoctorRow => {
      const login = loginByDoctor.get(doctor.doctorID.toLowerCase())
      if (!login && doctor.name === REMOVED_DOCTOR_NAME) return { doctor, status: { kind: 'removed' } }
      if (!login) return { doctor, status: { kind: 'no-login' } }
      if (!login.disabledAt) return { doctor, status: { kind: login.invitePending ? 'invited' : 'active', login } }
      const disabledAt = new Date(login.disabledAt)
      return { doctor, status: { kind: 'disabled', login, disabledAt, purgeAfter: new Date(disabledAt.getTime() + graceDays * DAY_MS) } }
    })
    .sort((a, b) => a.doctor.name.localeCompare(b.doctor.name))
}

// Must match AccountRemoval:GraceDays on the API (default 10). Display only: the API decides when to purge.
export function readGraceDays(raw: string | undefined): number {
  const parsed = Number.parseInt(raw ?? '', 10)
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 10
}
