import { useCallback } from 'react'
import { Link } from 'react-router'
import { listPatients } from '../api/patients'
import { formatDateOfBirth } from '../admin/patients'
import { useAuth } from '../auth/useAuth'
import { Empty, Loaded, PageHead } from '../shared/ui'
import { useLoad } from '../shared/useLoad'

export function DoctorPatients() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  // The API already limits a doctor to patients they have or had an appointment with.
  const load = useCallback(() => listPatients(token), [token])
  const { state } = useLoad(load, 'Could not load your patients')

  return (
    <section className="page">
      <PageHead title="My patients" />
      <Loaded state={state}>
        {(patients) =>
          patients.length === 0 ? (
            <Empty title="No patients yet." hint="Patients appear here once they book with you." />
          ) : (
            <div className="table-wrap">
              <table className="table table-cards">
                <thead>
                  <tr>
                    <th scope="col">Name</th>
                    <th scope="col">Date of birth</th>
                    <th scope="col">Phone</th>
                    <th scope="col">
                      <span className="sr-only">Actions</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {patients.map((patient) => (
                    <tr key={patient.patientId}>
                      <td className="cell-primary">
                        <span className="strong">{patient.name ?? 'No name'}</span>
                      </td>
                      <td data-label="Date of birth">{formatDateOfBirth(patient.dateOfBirth)}</td>
                      <td data-label="Phone">{patient.contactNumber || '—'}</td>
                      <td className="cell-actions">
                        <div className="row-actions">
                          <Link to={`/doctor/patients/${patient.patientId}`}>Open record</Link>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )
        }
      </Loaded>
    </section>
  )
}
