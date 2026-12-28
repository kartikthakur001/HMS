import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { UserSummary } from '../src/api/client.ts'
import type { PatientSummary } from '../src/api/patients.ts'
import { buildPatientRows, countLoginsWithoutRecord, formatDateOfBirth } from '../src/admin/patients.ts'

const patient = (patientId: string, name: string): PatientSummary => ({
  patientId,
  name,
  dateOfBirth: '1990-01-31',
  contactNumber: null,
  email: null,
})
const user = (id: string, patientId: string | null, disabledAt: string | null = null, role = 'Patient'): UserSummary => ({
  id,
  name: id,
  email: `${id}@x.io`,
  role,
  doctorId: null,
  patientId,
  disabledAt,
})

test('each patient gets its status from the login linked to the record', () => {
  const rows = buildPatientRows(
    [patient('AAA', 'Zed'), patient('bbb', 'Amy'), patient('ccc', 'Cat'), patient('ddd', 'Removed patient')],
    [user('u1', 'aaa'), user('u2', 'bbb', '2026-12-27T10:00:00Z'), user('u3', 'ccc', null, 'Doctor')],
    10,
  )
  assert.deepEqual(
    rows.map((r) => [r.patient.name, r.status.kind]),
    [['Amy', 'disabled'], ['Cat', 'no-login'], ['Removed patient', 'removed'], ['Zed', 'active']],
  )
  const amy = rows[0].status
  assert.equal(amy.kind === 'disabled' && amy.purgeAfter.toISOString(), '2027-01-06T10:00:00.000Z')
})

test('an active login wins over a disabled one on the same record, in either order', () => {
  const logins = [user('off', 'aaa', '2026-12-27T10:00:00Z'), user('on', 'aaa')]
  for (const users of [logins, [...logins].reverse()]) {
    const [row] = buildPatientRows([patient('aaa', 'Amy')], users, 10)
    assert.equal(row.status.kind === 'active' && row.status.login.id, 'on')
  }
})

test('patient logins with no record are counted', () => {
  assert.equal(countLoginsWithoutRecord([user('a', null), user('b', 'p'), user('c', null, null, 'Admin')]), 1)
})

test('a purged or missing date of birth shows as a dash', () => {
  assert.equal(formatDateOfBirth('0001-01-01'), '—')
  assert.equal(formatDateOfBirth(''), '—')
  assert.match(formatDateOfBirth('1990-01-31'), /31/)
})
