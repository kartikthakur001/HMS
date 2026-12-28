import { useCallback, useState } from 'react'
import { cancelAppointment, listAllAppointments, type Appointment } from '../api/appointments'
import { useAuth } from '../auth/useAuth'
import { localDate } from '../doctor/schedule'
import { canCancel, splitByTime } from '../shared/appointments'
import { AppointmentTable, type Column } from '../shared/AppointmentTable'
import { formatDateTime, formatVisit } from '../shared/format'
import { Confirm, Empty, ErrorText, Loaded, PageHead } from '../shared/ui'
import { useAction } from '../shared/useAction'
import { useLoad } from '../shared/useLoad'

const COLUMNS: Column[] = [
  { label: 'Doctor', value: (a) => a.doctorName },
  { label: 'Visit', value: (a) => formatVisit(a.durationMinutes, a.fee) },
  { label: 'Reason', value: (a) => a.reasonforVisit },
]

export function MyAppointments() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const load = useCallback(() => listAllAppointments(token), [token])
  const { state, reload } = useLoad(load, 'Could not load your appointments')
  const { busy, notice, error, run, clear } = useAction(reload)
  const [cancelling, setCancelling] = useState<Appointment | null>(null)

  const cancel = async () => {
    if (!cancelling) return
    await run(async () => {
      await cancelAppointment(cancelling.appointmentID, token)
      return 'Cancelled. Your doctor has been told.'
    })
    setCancelling(null)
  }

  const actions = (a: Appointment) =>
    canCancel(a) && (
      <button
        type="button"
        className="btn btn-row"
        disabled={busy}
        onClick={() => {
          clear()
          setCancelling(a)
        }}
      >
        Cancel
      </button>
    )

  return (
    <section className="page">
      <PageHead title="My appointments" notice={notice} />
      <ErrorText message={error} />
      {cancelling && (
        <Confirm
          question={`Cancel ${formatDateTime(cancelling.appointmentDateTime)}?`}
          detail={`${cancelling.doctorName} is told straight away.`}
          confirmLabel="Cancel appointment"
          busy={busy}
          onConfirm={cancel}
          onCancel={() => setCancelling(null)}
        />
      )}
      <Loaded state={state}>
        {(appointments) => {
          const { upcoming, past } = splitByTime(appointments, localDate(new Date()))
          if (appointments.length === 0) return <Empty title="No appointments yet." hint="Book one with Book appointment." />
          return (
            <>
              <h2>Upcoming</h2>
              {upcoming.length > 0 ? <AppointmentTable appointments={upcoming} columns={COLUMNS} actions={actions} /> : <p className="muted">Nothing booked.</p>}
              {past.length > 0 && (
                <>
                  <h2>Past and cancelled</h2>
                  <AppointmentTable appointments={past} columns={COLUMNS} />
                </>
              )}
            </>
          )
        }}
      </Loaded>
    </section>
  )
}
