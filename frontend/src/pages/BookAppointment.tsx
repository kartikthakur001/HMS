import { useCallback, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { bookAppointment, listBookedTimes } from '../api/appointments'
import { listDoctors, type DoctorSummary } from '../api/client'
import type { Slot } from '../api/schedule'
import { useAuth } from '../auth/useAuth'
import { freeSlots, groupBySpecialization, type SpecializationGroup } from '../patient/booking'
import { usePatientOrigin, type PatientOriginState } from '../patient/usePatientOrigin'
import { formatDay } from '../shared/format'
import { formatDistance, hospitalLocation } from '../shared/geo'
import { Empty, ErrorText, Loaded, PageHead } from '../shared/ui'
import { useAction } from '../shared/useAction'
import { useLoad } from '../shared/useLoad'

export function BookAppointment() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const load = useCallback(() => listDoctors(token), [token])
  const { state } = useLoad(load, 'Could not load the doctors')
  const [doctor, setDoctor] = useState<DoctorSummary | null>(null)
  const anyHospitalLocated = state.kind === 'ready' && state.data.some((d) => hospitalLocation(d) !== null)
  const patient = usePatientOrigin(state.kind === 'ready', anyHospitalLocated, session?.patientId, token)

  return (
    <section className="page">
      <PageHead title="Book an appointment" />
      <Loaded state={state}>
        {(doctors) => {
          if (doctors.length === 0) return <Empty title="No doctors are taking bookings yet." />
          const groups = groupBySpecialization(doctors, patient.origin)
          return (
            <>
              <h2>1. Choose a doctor</h2>
              <OrderNote patient={patient} groups={groups} />
              {groups.map((group) => (
                <section key={group.label} className="stack" aria-label={group.label}>
                  <h3 className="eyebrow">{group.label}</h3>
                  <div className="card-grid">
                    {group.doctors.map(({ doctor: d, distanceKm }) => (
                      <button key={d.doctorID} type="button" className="choice" aria-pressed={doctor?.doctorID === d.doctorID} onClick={() => setDoctor(d)}>
                        <strong>{d.name}</strong>
                        <span className="muted">
                          {d.hospitalAffiliation}
                          {distanceKm !== null && ` · ${formatDistance(distanceKm)}`}
                        </span>
                      </button>
                    ))}
                  </div>
                </section>
              ))}
              {doctor && <SlotPicker key={doctor.doctorID} doctor={doctor} />}
            </>
          )
        }}
      </Loaded>
    </section>
  )
}

// Says what the order is based on. Says nothing when the list is simply by name.
function orderNote({ asking, origin }: PatientOriginState, groups: SpecializationGroup<DoctorSummary>[]): string | null {
  if (asking) return 'Allow location access to see the nearest hospitals first.'
  if (origin?.kind === 'position') return 'Nearest hospital first, by straight-line distance. Your location stays in this browser.'
  const matched = groups.some((group) => group.doctors.some((entry) => entry.addressMatch !== null))
  return matched ? 'Ordered by the PIN code and city in your saved address, so this is approximate.' : null
}

function OrderNote({ patient, groups }: Readonly<{ patient: PatientOriginState; groups: SpecializationGroup<DoctorSummary>[] }>) {
  const note = orderNote(patient, groups)
  return note ? (
    <output className="muted">
      {note}
    </output>
  ) : null
}

function SlotPicker({ doctor }: Readonly<{ doctor: DoctorSummary }>) {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const patientId = session?.patientId
  const navigate = useNavigate()
  const load = useCallback(
    async () => freeSlots(doctor.schedules ?? [], await listBookedTimes(doctor.doctorID, token), new Date()),
    [doctor, token],
  )
  const { state, reload } = useLoad(load, 'Could not load free times')
  const { busy, error, run } = useAction(reload)
  const [slot, setSlot] = useState<Slot | null>(null)
  const [reason, setReason] = useState('')

  if (!patientId) return <ErrorText message="Your login isn’t linked to a patient record yet. Ask the admin to link it." />

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!slot || !reason.trim()) return
    const booked = await run(async () => {
      await bookAppointment(
        {
          patientID: patientId,
          doctorID: doctor.doctorID,
          reasonforVisit: reason.trim(),
          appointmentDateTime: `${slot.date}T${slot.startTime}`,
          status: 'Booked',
        },
        token,
      )
      return 'Booked'
    })
    if (booked) navigate('/patient/appointments')
    else setSlot(null)
  }

  return (
    <form className="card form-card" onSubmit={submit}>
      <h2>2. Pick a time with {doctor.name}</h2>
      <Loaded state={state}>
        {(slots) =>
          slots.length === 0 ? (
            <p className="muted">No free times. Try another doctor.</p>
          ) : (
            <div className="chips">
              {slots.map((s) => (
                <button key={s.scheduleID} type="button" className="chip" aria-pressed={slot?.scheduleID === s.scheduleID} onClick={() => setSlot(s)}>
                  {formatDay(s.date)} · {s.startTime.slice(0, 5)}
                </button>
              ))}
            </div>
          )
        }
      </Loaded>
      <label htmlFor="visit-reason">
        <span>3. Reason for the visit</span>{' '}
        <textarea id="visit-reason" rows={3} maxLength={200} value={reason} onChange={(e) => setReason(e.target.value)} />
      </label>
      <ErrorText message={error} />
      <div className="form-actions">
        <button type="submit" className="btn btn-primary" disabled={busy || !slot || !reason.trim()}>
          {busy ? 'Booking…' : 'Confirm booking'}
        </button>
      </div>
    </form>
  )
}
