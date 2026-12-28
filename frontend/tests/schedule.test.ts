import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { AppointmentSummary, Slot } from '../src/api/schedule.ts'
import { buildSlotRows, localDate, validateSlot } from '../src/doctor/schedule.ts'

const slot = (scheduleID: string, date: string, start: string, end: string): Slot => ({
  scheduleID,
  date,
  startTime: `${start}:00`,
  endTime: `${end}:00`,
  isAvailable: true,
})
const appointment = (at: string, status = 'Booked'): AppointmentSummary => ({ appointmentDateTime: at, patientName: 'Meera', status })
const today = '2026-12-28'

test('past slots are hidden and the rest are in time order', () => {
  const rows = buildSlotRows(
    [slot('c', '2026-12-30', '09:00', '09:30'), slot('old', '2026-12-27', '09:00', '09:30'), slot('a', today, '15:00', '15:30')],
    [],
    today,
  )
  assert.deepEqual(rows.map((r) => r.slot.scheduleID), ['a', 'c'])
})

test('a booked slot cannot be edited or removed; a cancelled booking frees it', () => {
  const slots = [slot('a', '2026-12-29', '10:00', '10:30')]
  const [booked] = buildSlotRows(slots, [appointment('2026-12-29T10:00:00')], today)
  assert.deepEqual([booked.appointments.length, booked.canEdit, booked.canRemove], [1, false, false])
  const [freed] = buildSlotRows(slots, [appointment('2026-12-29T10:00:00', 'Cancelled')], today)
  assert.deepEqual([freed.appointments.length, freed.canEdit, freed.canRemove], [0, true, true])
})

test('a booking on a shared boundary counts for the slot that starts then', () => {
  const rows = buildSlotRows(
    [slot('a', '2026-12-29', '10:00', '10:30'), slot('b', '2026-12-29', '10:30', '11:00')],
    [appointment('2026-12-29T10:30:00'), appointment('2026-12-29T11:00:00')],
    today,
  )
  assert.deepEqual(rows.map((r) => r.appointments.length), [0, 2])
})

test("today's free slot can be removed but not edited", () => {
  const [row] = buildSlotRows([slot('a', today, '15:00', '15:30')], [], today)
  assert.deepEqual([row.canEdit, row.canRemove], [false, true])
})

test('form rules: future date, end after start, no overlap', () => {
  const slots = [slot('a', '2026-12-29', '10:00', '10:30')]
  assert.ok(validateSlot({ date: today, start: '10:00', end: '10:30' }, slots, today).date)
  assert.ok(validateSlot({ date: '2026-12-29', start: '11:00', end: '11:00' }, slots, today).end)
  assert.ok(validateSlot({ date: '2026-12-29', start: '10:15', end: '10:45' }, slots, today).start)
  assert.deepEqual(validateSlot({ date: '2026-12-29', start: '10:30', end: '11:00' }, slots, today), {})
})

test('a slot being edited does not overlap itself', () => {
  const slots = [slot('a', '2026-12-29', '10:00', '10:30')]
  assert.deepEqual(validateSlot({ date: '2026-12-29', start: '10:15', end: '10:45' }, slots, today, 'a'), {})
})

test('local dates roll over months and years', () => {
  assert.equal(localDate(new Date(2026, 11, 31, 23, 30), 1), '2027-01-01')
})
