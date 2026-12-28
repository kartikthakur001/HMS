import { useCallback, useState } from 'react'
import { Link } from 'react-router'
import { cancelAppointment, listAllAppointments, updateAppointment, type Appointment } from '../api/appointments'
import { useAuth } from '../auth/useAuth'
import { nextSteps, type StatusStep } from '../doctor/clinical'
import { localDate } from '../doctor/schedule'
import { byTime, canCancel, splitByTime, STATUS_LABELS } from '../shared/appointments'
import { AppointmentTable, type Column } from '../shared/AppointmentTable'
import { formatDateTime, formatVisit } from '../shared/format'
import { Confirm, ErrorText, Loaded, PageHead } from '../shared/ui'
import { useAction } from '../shared/useAction'
import { useLoad } from '../shared/useLoad'

const COLUMNS: Column[] = [
  { label: 'Patient', value: (a) => <Link to={`/doctor/patients/${a.patientID}`}>{a.patientName}</Link> },
  { label: 'Reason', value: (a) => a.reasonforVisit },
  { label: 'Visit', value: (a) => formatVisit(a.durationMinutes, a.fee) },
]

export function DoctorToday() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const load = useCallback(() => listAllAppointments(token), [token])
  const { state, reload } = useLoad(load, 'Could not load your appointments')
  const { busy, notice, error, run, clear } = useAction(reload)
  const [cancelling, setCancelling] = useState<Appointment | null>(null)

  const move = (a: Appointment, step: StatusStep) =>
    run(async () => {
      const { patientID, doctorID, reasonforVisit, appointmentDateTime } = a
      await updateAppointment(a.appointmentID, { patientID, doctorID, reasonforVisit, appointmentDateTime, status: step.status }, token)
      return `${a.patientName}: ${STATUS_LABELS[step.status]}`
    })

  const cancel = async () => {
    if (!cancelling) return
    await run(async () => {
      await cancelAppointment(cancelling.appointmentID, token)
      return `Cancelled. ${cancelling.patientName} has been told.`
    })
    setCancelling(null)
  }

  const actions = (a: Appointment) => {
    const today = a.appointmentDateTime.slice(0, 10) === localDate(new Date())
    return (
      <>
        {today &&
          nextSteps(a.status).map((step) => (
            <button key={step.status} type="button" className="btn btn-row" disabled={busy} onClick={() => move(a, step)}>
              {step.label}
            </button>
          ))}
        {canCancel(a) && (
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
        )}
      </>
    )
  }

  return (
    <section className="page">
      <PageHead title="Today" notice={notice} />
      <ErrorText message={error} />
      {cancelling && (
        <Confirm
          question={`Cancel ${cancelling.patientName}, ${formatDateTime(cancelling.appointmentDateTime)}?`}
          detail="The patient is told straight away."
          confirmLabel="Cancel appointment"
          busy={busy}
          onConfirm={cancel}
          onCancel={() => setCancelling(null)}
        />
      )}
      <Loaded state={state}>
        {(appointments) => {
          const date = localDate(new Date())
          const todays = appointments.filter((a) => a.appointmentDateTime.slice(0, 10) === date).sort(byTime)
          const later = splitByTime(appointments, date).upcoming.filter((a) => a.appointmentDateTime.slice(0, 10) > date)
          return (
            <>
              {todays.length > 0 ? <AppointmentTable appointments={todays} columns={COLUMNS} actions={actions} /> : <p className="muted">No appointments today.</p>}
              {later.length > 0 && (
                <>
                  <h2>Coming up</h2>
                  <AppointmentTable appointments={later} columns={COLUMNS} actions={actions} />
                </>
              )}
            </>
          )
        }}
      </Loaded>
    </section>
  )
}
