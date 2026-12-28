import { useCallback } from 'react'
import { Link } from 'react-router'
import { listAllAppointments } from '../api/appointments'
import { getPatient } from '../api/records'
import { useAuth } from '../auth/useAuth'
import { localDate } from '../doctor/schedule'
import { splitByTime } from '../shared/appointments'
import { formatDateTime, formatDay } from '../shared/format'
import { Loaded, PageHead } from '../shared/ui'
import { useLoad } from '../shared/useLoad'

export function PatientHome() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const patientId = session?.patientId

  const load = useCallback(async () => {
    const [appointments, record] = await Promise.all([listAllAppointments(token), patientId ? getPatient(patientId, token) : null])
    return { next: splitByTime(appointments, localDate(new Date())).upcoming[0], prescription: record?.prescription ?? null }
  }, [token, patientId])
  const { state } = useLoad(load, 'Could not load your home page')

  return (
    <section className="page">
      <PageHead title={`Welcome, ${session?.userName ?? ''}`} />
      <Loaded state={state}>
        {({ next, prescription }) => (
          <div className="card-grid">
            <div className="card stack">
              <span className="eyebrow">Next appointment</span>
              {next ? (
                <>
                  <strong>{formatDateTime(next.appointmentDateTime)}</strong>
                  <span>{next.doctorName}</span>
                  <span className="muted">{next.reasonforVisit}</span>
                </>
              ) : (
                <span className="muted">Nothing booked.</span>
              )}
            </div>
            <div className="card stack">
              <span className="eyebrow">Need to see a doctor?</span>
              <span className="muted">Pick a doctor and a free slot.</span>
              <Link className="btn btn-primary btn-link" to="/patient/book">
                Book an appointment
              </Link>
            </div>
            <div className="card stack">
              <span className="eyebrow">Latest prescription</span>
              {prescription?.medicineDetails?.length ? (
                <>
                  {prescription.medicineDetails.map((line) => (
                    <span key={`${line.medicine}-${line.dosageInstructions}`}>
                      {line.medicine} · {line.dosageInstructions}
                    </span>
                  ))}
                  <span className="muted">Issued {formatDay(prescription.dateIssued)}</span>
                </>
              ) : (
                <span className="muted">None yet.</span>
              )}
            </div>
          </div>
        )}
      </Loaded>
    </section>
  )
}
