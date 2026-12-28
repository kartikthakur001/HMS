// Runs with Node's own test runner and type stripping (no extra packages): npm test
import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { DoctorSummary, UserSummary } from '../src/api/client.ts'
import { EMPTY_FORM, buildRows, normalisePhone, readGraceDays, specializationLabel, validateDoctorForm, validateLogin } from '../src/admin/doctors.ts'

const valid = {
  ...EMPTY_FORM,
  name: 'Dr. Ananya Rao',
  specialization: 'Cardiology',
  licenseNumber: 'PMC-20431',
  contactInfo: '98765 43210',
  hospitalAffiliation: 'City Care',
}
const none = new Set<string>()

test('a complete doctor form with no login passes', () => {
  assert.deepEqual(validateDoctorForm(valid, none), {})
})

test('form rules match the API validators', () => {
  assert.ok(validateDoctorForm({ ...valid, name: 'x'.repeat(21) }, none).name)
  assert.ok(validateDoctorForm({ ...valid, specialization: 'Surgery' }, none).specialization)
  assert.ok(validateDoctorForm({ ...valid, licenseNumber: '' }, none).licenseNumber)
  assert.ok(validateDoctorForm({ ...valid, hospitalAffiliation: 'x'.repeat(51) }, none).hospitalAffiliation)
  assert.ok(validateDoctorForm({ ...valid, contactInfo: '+91 98765 43210' }, none).contactInfo)
})

test('phone numbers are normalised to a form the API accepts', () => {
  const apiPattern = /^\(?\d{3}\)?[-\s]?\d{3}[-\s]?\d{4}$/
  assert.equal(normalisePhone('98765 43210'), '987-654-3210')
  assert.equal(normalisePhone('(987) 654-3210'), '987-654-3210')
  assert.ok(apiPattern.test(normalisePhone('98765 43210')))
})

test('the invite email is optional, checked when given, and may be longer than 30 characters', () => {
  assert.deepEqual(validateDoctorForm({ ...valid, email: 'dr.ananya.rao@city-care-hospital.example' }, none), {})
  assert.ok(validateDoctorForm({ ...valid, email: 'not-an-email' }, none).email)
  assert.ok(validateLogin(`${'a'.repeat(95)}@hms.local`, none).email)
  assert.ok(validateLogin('Ananya@hms.local', new Set(['ananya@hms.local'])).email)
})

const doctor = (doctorID: string, name: string): DoctorSummary => ({
  doctorID,
  name,
  specialization: 'Cardiology',
  licenseNumber: '',
  contactInfo: '',
  hospitalAffiliation: '',
})
const user = (id: string, role: string, links: { doctorId?: string; patientId?: string }, disabledAt: string | null = null): UserSummary => ({
  id,
  name: id,
  email: `${id}@x.io`,
  role,
  doctorId: links.doctorId ?? null,
  patientId: links.patientId ?? null,
  disabledAt,
})

test('each doctor gets its status from the login linked to it', () => {
  const rows = buildRows(
    [doctor('AAA', 'Zed'), doctor('bbb', 'Amy'), doctor('ccc', 'Cat'), doctor('ddd', 'Removed doctor')],
    [
      user('u1', 'Doctor', { doctorId: 'aaa' }),
      user('u2', 'Doctor', { doctorId: 'bbb' }, '2026-12-27T10:00:00Z'),
      // A patient login that happens to share an id with a doctor record must not count.
      user('u3', 'Patient', { patientId: 'ccc' }),
    ],
    10,
  )
  assert.deepEqual(
    rows.map((r) => [r.doctor.name, r.status.kind]),
    [
      ['Amy', 'disabled'],
      ['Cat', 'no-login'],
      ['Removed doctor', 'removed'],
      ['Zed', 'active'],
    ],
  )
  const amy = rows[0].status
  assert.equal(amy.kind === 'disabled' && amy.purgeAfter.toISOString(), '2027-01-06T10:00:00.000Z')
})

test('grace days fall back to the API default', () => {
  assert.equal(readGraceDays(undefined), 10)
  assert.equal(readGraceDays('14'), 14)
  assert.equal(readGraceDays('0'), 10)
})

test('specializations read as words', () => {
  assert.equal(specializationLabel('ObstetricsandGynecology'), 'Obstetrics and gynecology')
  assert.equal(specializationLabel('Unknown'), 'Unknown')
})

test('a doctor who has not set a password yet shows as invited', () => {
  const doctor = { doctorID: 'D1', name: 'Dr. Rao' } as DoctorSummary
  const login = { id: 'u1', role: 'Doctor', doctorId: 'd1', disabledAt: null, invitePending: true } as UserSummary
  assert.equal(buildRows([doctor], [login], 10)[0].status.kind, 'invited')
})
