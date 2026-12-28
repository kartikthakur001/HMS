// The API sends dates and times with no zone ("2026-12-29", "2026-12-29T10:00:00"). They are formatted as
// written, in UTC, so the browser's time zone can never move them.

export function formatDay(date: string): string {
  if (!date || date.startsWith('0001-')) return '—'
  const value = new Date(`${date.slice(0, 10)}T00:00:00Z`)
  if (Number.isNaN(value.getTime())) return '—'
  return value.toLocaleDateString(undefined, { weekday: 'short', day: 'numeric', month: 'short', timeZone: 'UTC' })
}

export function formatDateTime(value: string): string {
  return `${formatDay(value)} · ${value.slice(11, 16)}`
}

export function formatFee(fee: number | null | undefined): string {
  return fee === null || fee === undefined ? 'Price not set' : `₹${fee.toLocaleString('en-IN')}`
}

// Appointments made before visits had a length have neither a length nor a fee to show.
export function formatVisit(durationMinutes: number | null | undefined, fee: number | null | undefined): string {
  if (!durationMinutes) return '—'
  return `${durationMinutes} min · ${formatFee(fee)}`
}
