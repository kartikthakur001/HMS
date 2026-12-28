import { STATUS_LABELS } from './appointments'

const TONE: Readonly<Record<string, string>> = {
  Booked: 'pill-info',
  Waiting: 'pill-warn',
  InConsultation: 'pill-ok',
  Gone: 'pill-muted',
  NotBooked: 'pill-muted',
  Noshow: 'pill-bad',
  Cancelled: 'pill-bad',
}

export function StatusPill({ status }: Readonly<{ status: string }>) {
  return <span className={`pill ${TONE[status] ?? 'pill-muted'}`}>{STATUS_LABELS[status] ?? status}</span>
}
