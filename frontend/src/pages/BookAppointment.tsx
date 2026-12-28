import { useCallback, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { bookAppointment, listBookedTimes } from '../api/appointments'
import { listDoctors, type DoctorSummary } from '../api/client'
import type { Slot } from '../api/schedule'
import { useAuth } from '../auth/useAuth'
import { freeSlots, groupBySpecialization } from '../patient/booking'
import { formatDay } from '../shared/format'
import { Empty, ErrorText, Loaded, PageHead } from '../shared/ui'
import { useAction } from '../shared/useAction'
import { useLoad } from '../shared/useLoad'

export function BookAppointment() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const load = useCallback(() => listDoctors(token), [token])
  const { state } = useLoad(load, 'Could not load the doctors')
  const [doctor, setDoctor] = useState<DoctorSummary | null>(null)

  return (
    <section className="page">
      <PageHead title="Book an appointment" />
      <Loaded state={state}>
        {(doctors) =>
          doctors.length === 0 ? (
            <Empty title="No doctors are taking bookings yet." />
          ) : (
            <>
              <h2>1. Choose a doctor</h2>
              {groupBySpecialization(doctors).map((group) => (
                <section key={group.label} className="stack" aria-label={group.label}>
                  <h3 className="eyebrow">{group.label}</h3>
                  <div className="card-grid">
                    {group.doctors.map((d) => (
                      <button key={d.doctorID} type="button" className="choice" aria-pressed={doctor?.doctorID === d.doctorID} onClick={() => setDoctor(d)}>
                        <strong>{d.name}</strong>
                        <span className="muted">{d.hospitalAffiliation}</span>
                      </button>
                    ))}
                  </div>
                </section>
              ))}
              {doctor && <SlotPicker key={doctor.doctorID} doctor={doctor} />}
            </>
          )
        }
      </Loaded>
    </section>
  )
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
        <span>3. Reason for the visit</span>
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
