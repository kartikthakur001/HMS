import { useCallback, useState, type FormEvent } from 'react'
import { blockTime, getAvailability, setFees, unblockTime, type Availability, type BlockedTime } from '../api/schedule'
import { localDate } from '../doctor/schedule'
import { formatDay } from '../shared/format'
import { ErrorText, Loaded } from '../shared/ui'
import { useAction } from '../shared/useAction'
import { useLoad } from '../shared/useLoad'

type Run = (work: () => Promise<string>) => Promise<boolean>

// The doctor's visit prices and the time they take no visits.
export function DoctorAvailability({ doctorId, token }: Readonly<{ doctorId: string; token: string }>) {
  const load = useCallback(() => getAvailability(doctorId, token), [doctorId, token])
  const { state, reload } = useLoad(load, 'Could not load your prices and blocked time')
  const { busy, notice, error, run } = useAction(reload)

  return (
    <>
      {notice && <output className="notice">{notice}</output>}
      <ErrorText message={error} />
      <Loaded state={state}>
        {(availability) => (
          <>
            <Fees availability={availability} busy={busy} run={run} doctorId={doctorId} token={token} />
            <BlockedTimes blocks={availability.blockedTimes ?? []} busy={busy} run={run} doctorId={doctorId} token={token} />
          </>
        )}
      </Loaded>
    </>
  )
}

interface PartProps {
  busy: boolean
  run: Run
  doctorId: string
  token: string
}

// An empty box clears the price.
const toFee = (text: string): number | null => (text.trim() === '' ? null : Number(text))

function Fees({ availability, busy, run, doctorId, token }: Readonly<PartProps & { availability: Availability }>) {
  const [fee20, setFee20] = useState(String(availability.fee20Minutes ?? ''))
  const [fee40, setFee40] = useState(String(availability.fee40Minutes ?? ''))

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    await run(async () => {
      await setFees(doctorId, toFee(fee20), toFee(fee40), token)
      return 'Prices saved.'
    })
  }

  return (
    <form className="card form-card" onSubmit={submit}>
      <h2>Visit prices (₹)</h2>
      <div className="form-grid">
        <label htmlFor="fee-20">
          <span>20 minutes</span>{' '}
          <input id="fee-20" type="number" min="0" max="100000" value={fee20} onChange={(e) => setFee20(e.target.value)} />
        </label>
        <label htmlFor="fee-40">
          <span>40 minutes</span>{' '}
          <input id="fee-40" type="number" min="0" max="100000" value={fee40} onChange={(e) => setFee40(e.target.value)} />
        </label>
      </div>
      <div className="form-actions">
        <button type="submit" className="btn btn-primary" disabled={busy}>
          Save prices
        </button>
      </div>
    </form>
  )
}

function describe(block: BlockedTime): string {
  const hours = block.startTime && block.endTime ? `${block.startTime.slice(0, 5)} to ${block.endTime.slice(0, 5)}` : 'whole day'
  return `${formatDay(block.date)}, ${hours}`
}

function BlockedTimes({ blocks, busy, run, doctorId, token }: Readonly<PartProps & { blocks: BlockedTime[] }>) {
  const [date, setDate] = useState('')
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const today = localDate(new Date())
  const upcoming = blocks
    .filter((block) => block.date >= today)
    .sort((a, b) => a.date.localeCompare(b.date) || (a.startTime ?? '').localeCompare(b.startTime ?? ''))

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const added = await run(async () => {
      await blockTime(doctorId, { date, startTime: start ? `${start}:00` : null, endTime: end ? `${end}:00` : null }, token)
      return 'Time blocked. Visits already booked in it stay until you cancel them.'
    })
    if (!added) return
    setDate('')
    setStart('')
    setEnd('')
  }

  const remove = (block: BlockedTime) =>
    run(async () => {
      await unblockTime(doctorId, block.blockedTimeID, token)
      return `Unblocked ${describe(block)}.`
    })

  return (
    <form className="card form-card" onSubmit={submit}>
      <h2>Blocked time</h2>
      <p className="muted">Leave both times empty to block the whole day.</p>
      <div className="form-grid">
        <label htmlFor="block-date">
          <span>Date</span>{' '}
          <input id="block-date" type="date" min={today} required value={date} onChange={(e) => setDate(e.target.value)} />
        </label>
        <label htmlFor="block-start">
          <span>From</span>{' '}
          <input id="block-start" type="time" value={start} onChange={(e) => setStart(e.target.value)} />
        </label>
        <label htmlFor="block-end">
          <span>To</span>{' '}
          <input id="block-end" type="time" value={end} onChange={(e) => setEnd(e.target.value)} />
        </label>
      </div>
      <div className="form-actions">
        <button type="submit" className="btn btn-primary" disabled={busy || !date}>
          Block time
        </button>
      </div>
      {upcoming.map((block) => (
        <div key={block.blockedTimeID} className="row-actions">
          <span>{describe(block)}</span>
          <button type="button" className="btn btn-row" disabled={busy} onClick={() => remove(block)}>
            Unblock
          </button>
        </div>
      ))}
    </form>
  )
}
