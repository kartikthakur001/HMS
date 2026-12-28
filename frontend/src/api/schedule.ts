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

// Mirrors DoctorMicroservice.Entities.BlockedTimeDto. No times means the whole day.
export interface BlockedTime {
  blockedTimeID: string
  date: string
  startTime: string | null
  endTime: string | null
}

export interface Availability {
  fee20Minutes: number | null
  fee40Minutes: number | null
  blockedTimes: BlockedTime[] | null
}

export function getAvailability(doctorId: string, token: string): Promise<Availability> {
  return getJson<Availability>(`/Doctors/${encodeURIComponent(doctorId)}/GetDoctorByIdAsync`, token)
}

export async function setFees(doctorId: string, fee20Minutes: number | null, fee40Minutes: number | null, token: string): Promise<void> {
  await send('/Doctors/FeesAsync', { method: 'PUT', body: JSON.stringify({ doctorId, fee20Minutes, fee40Minutes }) }, token)
}

export async function blockTime(doctorId: string, block: Omit<BlockedTime, 'blockedTimeID'>, token: string): Promise<void> {
  await send('/Doctors/BlockedTimesAsync', { method: 'POST', body: JSON.stringify({ doctorId, ...block }) }, token)
}

export async function unblockTime(doctorId: string, blockedTimeId: string, token: string): Promise<void> {
  const query = new URLSearchParams({ DoctorId: doctorId, BlockedTimeId: blockedTimeId })
  await send(`/Doctors/BlockedTimesAsync?${query}`, { method: 'DELETE' }, token)
}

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
