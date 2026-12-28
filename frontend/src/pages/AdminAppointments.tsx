import { useCallback, useState } from 'react'
import { listAllAppointments } from '../api/appointments'
import { useAuth } from '../auth/useAuth'
import { byTime, STATUS_LABELS } from '../shared/appointments'
import { AppointmentTable, type Column } from '../shared/AppointmentTable'
import { Empty, Loaded, PageHead } from '../shared/ui'
import { useLoad } from '../shared/useLoad'

const COLUMNS: Column[] = [
  { label: 'Patient', value: (a) => a.patientName },
  { label: 'Doctor', value: (a) => a.doctorName },
  { label: 'Reason', value: (a) => a.reasonforVisit },
]

export function AdminAppointments() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const load = useCallback(() => listAllAppointments(token), [token])
  const { state } = useLoad(load, 'Could not load appointments')
  const [status, setStatus] = useState('')

  return (
    <section className="page">
      <PageHead title="All appointments">
        <label className="btn-head">
          <span className="sr-only">Status</span>{' '}
          <select className="chip" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">All statuses</option>
            {Object.entries(STATUS_LABELS).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </select>
        </label>
      </PageHead>
      <Loaded state={state}>
        {(appointments) => {
          const shown = appointments.filter((a) => !status || a.status === status).sort((a, b) => byTime(b, a))
          return shown.length > 0 ? <AppointmentTable appointments={shown} columns={COLUMNS} /> : <Empty title="No appointments to show." />
        }}
      </Loaded>
    </section>
  )
}
