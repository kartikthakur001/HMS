import { getJson, send } from './client'

// Mirrors AppointmentMicroservice.Entities.AppointmentDto.
export interface Appointment {
  appointmentID: string
  patientID: string
  patientName: string
  doctorID: string
  doctorName: string
  reasonforVisit: string
  appointmentDateTime: string // "yyyy-mm-ddThh:mm:ss", no zone
  status: string
  cancelledBy: string | null
  cancellationNote: string | null
  durationMinutes: number | null // null on appointments made before visits had a length
  fee: number | null // rupees at the time of booking
}

export type AppointmentInput = Pick<
  Appointment,
  'patientID' | 'doctorID' | 'reasonforVisit' | 'appointmentDateTime' | 'status'
> & { durationMinutes?: number }

// Mirrors AppointmentMicroservice.Queries.SlotDto and SlotDayDto. No free lengths means the time is taken.
export interface OpenTime {
  startsAt: string // "yyyy-mm-ddThh:mm:ss", clinic time
  freeMinutes: number[]
}

export interface OpenDay {
  date: string
  alreadyBooked: boolean
  slots: OpenTime[]
}

// The API returns only what the caller may see: a patient's own, a doctor's own, everything for the admin.
export function listAllAppointments(token: string): Promise<Appointment[]> {
  return getJson<Appointment[]>('/Appointments/GetAllAppointmentsAsync', token)
}

export function listOpenDays(doctorId: string, patientId: string, token: string): Promise<OpenDay[]> {
  return getJson<OpenDay[]>(`/Appointments/SlotsAsync?${new URLSearchParams({ doctorId, patientId })}`, token)
}

export async function bookAppointment(input: AppointmentInput, token: string): Promise<void> {
  await send('/Appointments/FixAppointmentAsync', { method: 'POST', body: JSON.stringify(input) }, token)
}

export async function updateAppointment(id: string, input: AppointmentInput, token: string): Promise<void> {
  const query = new URLSearchParams({ id })
  await send(`/Appointments/UpdateAppointmentAsync?${query}`, { method: 'PUT', body: JSON.stringify(input) }, token)
}

export async function cancelAppointment(id: string, token: string): Promise<void> {
  await send(`/Appointments/${encodeURIComponent(id)}/CancelAsync`, { method: 'POST', body: JSON.stringify({}) }, token)
}
