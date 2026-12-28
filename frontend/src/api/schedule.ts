import { getJson, send } from './client'

// Mirrors DoctorMicroservice.Entities.ScheduleDto. Date is "yyyy-mm-dd", times are "hh:mm:ss".
export interface Slot {
  scheduleID: string
  date: string
  startTime: string
  endTime: string
  isAvailable: boolean
}

// The fields of AppointmentDto needed to tell which slots are taken.
export interface AppointmentSummary {
  appointmentDateTime: string
  patientName: string
  status: string
}

export type SlotInput = Omit<Slot, 'scheduleID'> & { doctorId: string }

export async function listSlots(doctorId: string, token: string): Promise<Slot[]> {
  const doctor = await getJson<{ schedules: Slot[] | null }>(`/Doctors/${encodeURIComponent(doctorId)}/GetDoctorByIdAsync`, token)
  return doctor.schedules ?? []
}

// The API returns only the caller's own appointments.
export function listAppointments(token: string): Promise<AppointmentSummary[]> {
  return getJson<AppointmentSummary[]>('/Appointments/GetAllAppointmentsAsync', token)
}

export async function addSlot(slot: SlotInput, token: string): Promise<void> {
  await send('/Doctors/AddSchedulesAsync', { method: 'POST', body: JSON.stringify(slot) }, token)
}

export async function updateSlot(scheduleId: string, slot: SlotInput, token: string): Promise<void> {
  const query = new URLSearchParams({ ScheduleId: scheduleId })
  await send(`/Doctors/UpdateSchedulesAsync?${query}`, { method: 'PUT', body: JSON.stringify(slot) }, token)
}

export async function deleteSlot(scheduleId: string, doctorId: string, token: string): Promise<void> {
  const query = new URLSearchParams({ ScheduleId: scheduleId, DoctorId: doctorId })
  await send(`/Doctors/DeleteScheduleAsync?${query}`, { method: 'DELETE' }, token)
}
