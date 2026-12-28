import { specializationLabel } from '../admin/doctors.ts'
import type { AppointmentSummary, Slot } from '../api/schedule'
import { buildSlotRows, localDate } from '../doctor/schedule.ts'

// Slots a patient can still book: open, not yet started, and with no live appointment. The API re-checks,
// so a slot taken in the meantime is refused there.
export function freeSlots(slots: Slot[], bookedTimes: string[], now: Date): Slot[] {
  const today = localDate(now)
  const clock = `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}:00`
  const booked: AppointmentSummary[] = bookedTimes.map((appointmentDateTime) => ({ appointmentDateTime, patientName: '', status: 'Booked' }))
  return buildSlotRows(slots, booked, today)
    .filter((row) => row.appointments.length === 0 && row.slot.isAvailable)
    .map((row) => row.slot)
    .filter((slot) => slot.date > today || slot.startTime > clock)
}

export interface SpecializationGroup<T> {
  label: string
  doctors: T[]
}

// Groups and the doctors inside them are both in alphabetical order.
export function groupBySpecialization<T extends { name: string; specialization: string }>(doctors: T[]): SpecializationGroup<T>[] {
  const groups = new Map<string, T[]>()
  for (const doctor of [...doctors].sort((a, b) => a.name.localeCompare(b.name))) {
    const label = specializationLabel(doctor.specialization)
    const group = groups.get(label)
    if (group) group.push(doctor)
    else groups.set(label, [doctor])
  }
  return [...groups]
    .sort(([a], [b]) => a.localeCompare(b))
    .map(([label, members]) => ({ label, doctors: members }))
}
