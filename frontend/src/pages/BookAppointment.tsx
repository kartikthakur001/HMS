import { useCallback, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { bookAppointment, listOpenDays, type OpenDay, type OpenTime } from '../api/appointments'
import { listDoctors, type DoctorSummary } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { groupBySpecialization, type SpecializationGroup } from '../patient/booking'
import { usePatientOrigin, type PatientOriginState } from '../patient/usePatientOrigin'
import { formatDay, formatFee } from '../shared/format'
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

const VISIT_LENGTHS = [20, 40] as const

function SlotPicker({ doctor }: Readonly<{ doctor: DoctorSummary }>) {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const patientId = session?.patientId
  const navigate = useNavigate()
  const load = useCallback(
    async () => (patientId ? listOpenDays(doctor.doctorID, patientId, token) : []),
    [doctor, patientId, token],
  )
  const { state, reload } = useLoad(load, 'Could not load free times')
  const { busy, error, run } = useAction(reload)
  const [minutes, setMinutes] = useState<number>(VISIT_LENGTHS[0])
  const [date, setDate] = useState<string | null>(null)
  const [startsAt, setStartsAt] = useState<string | null>(null)
  const [reason, setReason] = useState('')

  if (!patientId) return <ErrorText message="Your login isn’t linked to a patient record yet. Ask the admin to link it." />

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!startsAt || !reason.trim()) return
    const booked = await run(async () => {
      await bookAppointment(
        {
          patientID: patientId,
          doctorID: doctor.doctorID,
          reasonforVisit: reason.trim(),
          appointmentDateTime: startsAt,
          durationMinutes: minutes,
          status: 'Booked',
        },
        token,
      )
      return 'Booked'
    })
    if (booked) navigate('/patient/appointments')
    else setStartsAt(null)
  }

  const fee = (length: number) => (length === 40 ? doctor.fee40Minutes : doctor.fee20Minutes)

  return (
    <form className="card form-card" onSubmit={submit}>
      <h2>2. Pick a visit with {doctor.name}</h2>
      <div className="chips">
        {VISIT_LENGTHS.map((length) => (
          <button
            key={length}
            type="button"
            className="chip"
            aria-pressed={minutes === length}
            onClick={() => {
              setMinutes(length)
              setStartsAt(null)
            }}
          >
            {length} min · {formatFee(fee(length))}
          </button>
        ))}
      </div>
      <Loaded state={state}>
        {(days) => (
          <DayTimes
            days={days}
            minutes={minutes}
            date={date}
            startsAt={startsAt}
            onDate={(next) => {
              setDate(next)
              setStartsAt(null)
            }}
            onTime={setStartsAt}
          />
        )}
      </Loaded>
      <label htmlFor="visit-reason">
        <span>3. Reason for the visit</span>{' '}
        <textarea id="visit-reason" rows={3} maxLength={200} value={reason} onChange={(e) => setReason(e.target.value)} />
      </label>
      <ErrorText message={error} />
      <div className="form-actions">
        <button type="submit" className="btn btn-primary" disabled={busy || !startsAt || !reason.trim()}>
          {busy ? 'Booking…' : 'Confirm booking'}
        </button>
      </div>
    </form>
  )
}

function DayTimes({
  days,
  minutes,
  date,
  startsAt,
  onDate,
  onTime,
}: Readonly<{
  days: OpenDay[]
  minutes: number
  date: string | null
  startsAt: string | null
  onDate: (date: string) => void
  onTime: (startsAt: string) => void
}>) {
  if (days.length === 0) return <p className="muted">No free times. Try another doctor.</p>
  const day = days.find((d) => d.date === date) ?? days[0]
  const canTake = (time: OpenTime) => !day.alreadyBooked && time.freeMinutes.includes(minutes)

  return (
    <>
      <div className="chips">
        {days.map((d) => (
          <button key={d.date} type="button" className="chip" aria-pressed={day.date === d.date} onClick={() => onDate(d.date)}>
            {formatDay(d.date)}
          </button>
        ))}
      </div>
      {day.alreadyBooked && <p className="muted">You already have a booking with this doctor that day. Cancel it to pick another time.</p>}
      <div className="chips">
        {day.slots.map((time) => (
          <button
            key={time.startsAt}
            type="button"
            className="chip"
            disabled={!canTake(time)}
            aria-pressed={startsAt === time.startsAt}
            onClick={() => onTime(time.startsAt)}
          >
            {time.startsAt.slice(11, 16)}
          </button>
        ))}
      </div>
    </>
  )
}
