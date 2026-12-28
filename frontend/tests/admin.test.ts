import assert from 'node:assert/strict'
import { test } from 'node:test'
import { describeAction, describeActor, parseUtc } from '../src/admin/activity.ts'
import { appointmentsToday, noShowsThisMonth } from '../src/admin/overview.ts'
import { linkableRecords } from '../src/admin/roles.ts'
import type { AuditEntry } from '../src/api/activity.ts'
import type { Appointment } from '../src/api/appointments.ts'
import type { UserSummary } from '../src/api/client.ts'

const entry = (path: string, extra: Partial<AuditEntry> = {}): AuditEntry => ({
  id: '1', atUtc: '2026-12-28T06:00:00', actorId: 'a', impersonatedUserId: null, method: 'POST', path, statusCode: 200, ...extra,
})
const nameOf = (id: string) => ({ a: 'Kartik', u: 'Meera' })[id] ?? 'someone'

test('audit entries read as sentences', () => {
  assert.equal(describeAction(entry('/Auth/u/DisableAsync'), nameOf), 'Disabled Meera')
  assert.equal(describeAction(entry('/Appointments/x/CancelAsync'), nameOf), 'Cancelled an appointment')
  assert.equal(describeAction(entry('/Doctors/CreateDoctorRecordAsync', { statusCode: 400 }), nameOf), 'Added a doctor record (refused, 400)')
  assert.equal(describeActor(entry('/x', { impersonatedUserId: 'u' }), nameOf), 'Kartik as Meera')
  assert.equal(parseUtc('2026-12-28T06:00:00').toISOString(), '2026-12-28T06:00:00.000Z')
})

test('overview counts', () => {
  const at = (appointmentDateTime: string, status: string) => ({ appointmentDateTime, status }) as Appointment
  const all = [at('2026-12-28T10:00:00', 'Booked'), at('2026-12-28T09:00:00', 'Cancelled'), at('2026-12-02T10:00:00', 'Noshow')]
  assert.equal(appointmentsToday(all, '2026-12-28').length, 1)
  assert.equal(noShowsThisMonth(all, '2026-12-28'), 1)
})

test('a record already linked to another login is not offered', () => {
  const users = [{ id: 'u1', role: 'Doctor', doctorId: 'D1' }] as UserSummary[]
  const records = [{ id: 'd1', name: 'Rao' }, { id: 'd2', name: 'Sethi' }]
  assert.deepEqual(linkableRecords(records, users, 'Doctor', 'u2').map((r) => r.id), ['d2'])
  assert.equal(linkableRecords(records, users, 'Doctor', 'u1').length, 2)
})
