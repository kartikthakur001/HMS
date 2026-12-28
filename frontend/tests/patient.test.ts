import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { Appointment } from '../src/api/appointments.ts'
import type { Slot } from '../src/api/schedule.ts'
import { freeSlots, groupBySpecialization } from '../src/patient/booking.ts'
import { parseCoordinates } from '../src/shared/geo.ts'
import { validateDetails, type DetailsForm } from '../src/patient/profile.ts'
import { canCancel, splitByTime } from '../src/shared/appointments.ts'

const slot = (scheduleID: string, date: string, start: string, isAvailable = true): Slot => ({
  scheduleID,
  date,
  startTime: `${start}:00`,
  endTime: `${start.slice(0, 2)}:59:00`,
  isAvailable,
})

test('only open, unbooked slots that have not started are offered', () => {
  const now = new Date(2026, 11, 28, 12, 0)
  const slots = [
    slot('past', '2026-12-28', '09:00'),
    slot('later', '2026-12-28', '15:00'),
    slot('booked', '2026-12-29', '10:00'),
    slot('closed', '2026-12-29', '11:00', false),
    slot('free', '2026-12-29', '12:00'),
  ]
  assert.deepEqual(freeSlots(slots, ['2026-12-29T10:00:00'], now).map((s) => s.scheduleID), ['later', 'free'])
})

const appointment = (appointmentDateTime: string, status: string) => ({ appointmentDateTime, status }) as Appointment

test('appointments split into upcoming and past, and only booked or waiting ones can be cancelled', () => {
  const all = [appointment('2026-12-30T10:00:00', 'Booked'), appointment('2026-12-30T09:00:00', 'Cancelled'), appointment('2026-12-01T10:00:00', 'Gone')]
  const { upcoming, past } = splitByTime(all, '2026-12-28')
  assert.deepEqual(upcoming.map((a) => a.status), ['Booked'])
  assert.deepEqual(past.map((a) => a.status), ['Cancelled', 'Gone'])
  assert.deepEqual(all.map(canCancel), [true, false, false])
})

test('profile rules match the API validator', () => {
  const good: DetailsForm = {
    name: 'Meera Kapoor', dateOfBirth: '1986-08-14', gender: 'female', contactNumber: '9876540012', email: '',
    address: 'Sector 70, Mohali', emergencyContact: '9876540013', bloodType: '', allergies: '', medicalHistory: '',
  }
  assert.deepEqual(validateDetails(good), {})
  assert.deepEqual(Object.keys(validateDetails({ ...good, address: '', contactNumber: '12' })), ['address', 'contactNumber'])
})

const listed = (groups: ReturnType<typeof groupBySpecialization>) =>
  groups.map((g) => [g.label, g.doctors.map((entry) => entry.doctor.name)])

const hospital = (name: string, latitude: number | null, longitude: number | null, pin: string | null, city: string | null) => ({
  name,
  specialization: 'Cardiology',
  hospitalLatitude: latitude,
  hospitalLongitude: longitude,
  hospitalPinCode: pin,
  hospitalCity: city,
})

const DOCTORS = [
  hospital('Asha', 28.6139, 77.209, '110001', 'Delhi'),
  hospital('Bela', 30.7046, 76.7179, '160055', 'Mohali'),
  hospital('Chand', 30.7333, 76.7794, '160017', 'Chandigarh'),
  hospital('Dev', null, null, null, null),
]

test('doctors are grouped by specialization, by name when the patient has no origin', () => {
  const groups = groupBySpecialization(
    [
      { name: 'Zed', specialization: 'Cardiology' },
      { name: 'Uma', specialization: 'ObstetricsandGynecology' },
      { name: 'Asha', specialization: 'cardiology' },
    ],
    null,
  )
  assert.deepEqual(listed(groups), [
    ['Cardiology', ['Asha', 'Zed']],
    ['Obstetrics and gynecology', ['Uma']],
  ])
})

test('a position orders by distance to the hospital, unlocated hospitals last', () => {
  const origin = { kind: 'position', coordinates: { latitude: 30.7333, longitude: 76.78 } } as const
  assert.deepEqual(listed(groupBySpecialization(DOCTORS, origin)), [['Cardiology', ['Chand', 'Bela', 'Asha', 'Dev']]])
})

test('an address orders by PIN code, then PIN area, then city', () => {
  const byPin = groupBySpecialization(DOCTORS, { kind: 'address', address: 'House 4, Mohali 160055' })
  assert.deepEqual(listed(byPin), [['Cardiology', ['Bela', 'Chand', 'Asha', 'Dev']]])

  const byCity = groupBySpecialization(DOCTORS, { kind: 'address', address: '12 Mall Road, delhi' })
  assert.deepEqual(listed(byCity), [['Cardiology', ['Asha', 'Bela', 'Chand', 'Dev']]])
})

test('coordinates are read from the text that map sites copy', () => {
  assert.deepEqual(parseCoordinates(' 30.7333, 76.7794 '), { latitude: 30.7333, longitude: 76.7794 })
  for (const bad of ['', '30.7', '91, 0', '0, 181', 'a, b', '1, 2, 3']) assert.equal(parseCoordinates(bad), null, bad)
})
