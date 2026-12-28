// Pure logic for the doctor's My schedule screen: which slots are booked, what can change, and form rules.
// Dates and times are compared as the text the API sends ("2026-12-29", "10:00:00"), which sorts correctly
// and is never shifted by the browser's time zone. The API matches bookings to slots the same way.

import type { AppointmentSummary, Slot } from '../api/schedule'

export interface SlotRow {
  slot: Slot
  // Live appointments inside this slot, earliest first.
  appointments: AppointmentSummary[]
  // The API only accepts a new or changed slot dated after today, so today's can be removed but not edited.
  canEdit: boolean
  canRemove: boolean
}

// Cancelled and NotBooked appointments don't hold a slot.
const FREEING_STATUSES: ReadonlySet<string> = new Set(['Cancelled', 'NotBooked'])

function contains(slot: Slot, date: string, time: string, includeEnd: boolean): boolean {
  return slot.date === date && slot.startTime <= time && (time < slot.endTime || (includeEnd && time === slot.endTime))
}

// The API lets a booking land exactly on a slot's end time. When the next slot starts at that moment, the
// appointment belongs to the next one; only otherwise does it count for the slot that ends there.
function slotFor(slots: Slot[], appointment: AppointmentSummary): Slot | undefined {
  const date = appointment.appointmentDateTime.slice(0, 10)
  const time = `${appointment.appointmentDateTime.slice(11, 16)}:00`
  return slots.find((s) => contains(s, date, time, false)) ?? slots.find((s) => contains(s, date, time, true))
}

// Today's and later slots in time order. Past ones are left out.
export function buildSlotRows(slots: Slot[], appointments: AppointmentSummary[], today: string): SlotRow[] {
  const taken = new Map<string, AppointmentSummary[]>()
  for (const appointment of appointments) {
    if (FREEING_STATUSES.has(appointment.status)) continue
    const slot = slotFor(slots, appointment)
    if (slot) taken.set(slot.scheduleID, [...(taken.get(slot.scheduleID) ?? []), appointment])
  }

  return slots
    .filter((slot) => slot.date >= today)
    .sort((a, b) => a.date.localeCompare(b.date) || a.startTime.localeCompare(b.startTime))
    .map((slot) => {
      const booked = (taken.get(slot.scheduleID) ?? []).sort((a, b) => a.appointmentDateTime.localeCompare(b.appointmentDateTime))
      const free = booked.length === 0
      return { slot, appointments: booked, canEdit: free && slot.date > today, canRemove: free }
    })
}

// Times here are "hh:mm", as a time input gives them.
export interface SlotForm {
  date: string
  start: string
  end: string
}

export type SlotErrors = Partial<Record<keyof SlotForm, string>>

// editingId is the slot being changed, so it isn't counted as overlapping itself.
export function validateSlot(form: SlotForm, slots: Slot[], today: string, editingId?: string): SlotErrors {
  const errors: SlotErrors = {}
  if (!form.date) errors.date = 'Pick a date.'
  else if (form.date <= today) errors.date = 'Pick a date after today.'
  if (!form.start) errors.start = 'Enter a start time.'
  // The API reads 00:00 as "no time given" and refuses it.
  else if (form.start === '00:00') errors.start = 'Start after midnight, for example 00:01.'
  if (!form.end) errors.end = 'Enter an end time.'
  else if (form.start && form.end <= form.start) errors.end = 'End must be later than the start.'
  if (Object.keys(errors).length > 0) return errors

  const overlaps = slots.some(
    (slot) =>
      slot.scheduleID !== editingId &&
      slot.date === form.date &&
      `${form.start}:00` < slot.endTime &&
      `${form.end}:00` > slot.startTime,
  )
  if (overlaps) errors.start = 'This overlaps another slot on that day.'
  return errors
}

// The calendar date where the doctor is, as "yyyy-mm-dd", plus a number of days.
export function localDate(now: Date, addDays = 0): string {
  const date = new Date(now.getFullYear(), now.getMonth(), now.getDate() + addDays)
  const two = (n: number) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}`
}
