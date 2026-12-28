import type { Appointment } from '../api/appointments'

export const STATUS_LABELS: Readonly<Record<string, string>> = {
  Booked: 'Booked',
  Waiting: 'Waiting',
  InConsultation: 'In consultation',
  Noshow: 'No-show',
  Gone: 'Completed',
  NotBooked: 'Not booked',
  Cancelled: 'Cancelled',
}

const OVER: ReadonlySet<string> = new Set(['Gone', 'Noshow', 'NotBooked', 'Cancelled'])

// The API only cancels an appointment that hasn't started.
export function canCancel(appointment: Appointment): boolean {
  return appointment.status === 'Booked' || appointment.status === 'Waiting'
}

export function byTime(a: Appointment, b: Appointment): number {
  return a.appointmentDateTime.localeCompare(b.appointmentDateTime)
}

// Upcoming: today or later and not finished, soonest first. Everything else is past, latest first.
export function splitByTime(appointments: Appointment[], today: string): { upcoming: Appointment[]; past: Appointment[] } {
  const isUpcoming = (a: Appointment) => a.appointmentDateTime.slice(0, 10) >= today && !OVER.has(a.status)
  return {
    upcoming: appointments.filter(isUpcoming).sort(byTime),
    past: appointments.filter((a) => !isUpcoming(a)).sort((a, b) => byTime(b, a)),
  }
}
