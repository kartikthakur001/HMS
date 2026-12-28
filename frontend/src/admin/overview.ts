import type { Appointment } from '../api/appointments'

export function appointmentsToday(appointments: Appointment[], today: string): Appointment[] {
  return appointments
    .filter((a) => a.appointmentDateTime.slice(0, 10) === today && a.status !== 'Cancelled')
    .sort((a, b) => a.appointmentDateTime.localeCompare(b.appointmentDateTime))
}

export function noShowsThisMonth(appointments: Appointment[], today: string): number {
  return appointments.filter((a) => a.status === 'Noshow' && a.appointmentDateTime.startsWith(today.slice(0, 7))).length
}
