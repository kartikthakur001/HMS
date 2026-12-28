import { useCallback } from 'react'
import { listAllAppointments } from '../api/appointments'
import { listDoctors } from '../api/client'
import { listPatients } from '../api/patients'
import { readGraceDays } from '../admin/doctors'
import { appointmentsToday, noShowsThisMonth } from '../admin/overview'
import { REMOVED_PATIENT_NAME } from '../admin/patients'
import { useAuth } from '../auth/useAuth'
import { localDate } from '../doctor/schedule'
import { AppointmentTable, type Column } from '../shared/AppointmentTable'
import { Loaded, PageHead } from '../shared/ui'
import { useLoad } from '../shared/useLoad'

const GRACE_DAYS = readGraceDays(import.meta.env.VITE_ACCOUNT_GRACE_DAYS)

const COLUMNS: Column[] = [
  { label: 'Patient', value: (a) => a.patientName },
  { label: 'Doctor', value: (a) => a.doctorName },
]

export function AdminOverview() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const load = useCallback(async () => {
    const [doctors, patients, appointments] = await Promise.all([listDoctors(token), listPatients(token), listAllAppointments(token)])
    const today = localDate(new Date())
    const todays = appointmentsToday(appointments, today)
    return {
      todays,
      stats: [
        ['Doctors', doctors.filter((d) => d.name !== 'Removed doctor').length],
        ['Patients', patients.filter((p) => p.name !== REMOVED_PATIENT_NAME).length],
        ['Appointments today', todays.length],
        ['No-shows this month', noShowsThisMonth(appointments, today)],
      ] as const,
    }
  }, [token])
  const { state } = useLoad(load, 'Could not load the overview')

  return (
    <section className="page">
      <PageHead title="Overview" />
      <Loaded state={state}>
        {({ stats, todays }) => (
          <>
            <div className="card-grid">
              {stats.map(([label, value]) => (
                <div key={label} className="card stack">
                  <span className="muted">{label}</span>
                  <span className="big">{value}</span>
                </div>
              ))}
            </div>
            <p className="muted">Removed accounts are deleted after {GRACE_DAYS} days (set in app config).</p>
            <h2>Today</h2>
            {todays.length > 0 ? <AppointmentTable appointments={todays} columns={COLUMNS} /> : <p className="muted">No appointments today.</p>}
          </>
        )}
      </Loaded>
    </section>
  )
}
