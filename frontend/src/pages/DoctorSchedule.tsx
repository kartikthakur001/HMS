import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { addSlot, deleteSlot, listAppointments, listSlots, updateSlot, type AppointmentSummary, type Slot } from '../api/schedule'
import { useAuth } from '../auth/useAuth'
import { buildSlotRows, localDate, validateSlot, type SlotErrors, type SlotForm, type SlotRow } from '../doctor/schedule'

type LoadState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; slots: Slot[]; appointments: AppointmentSummary[] }

// What the form is doing: nothing, adding a slot, or changing one.
type Editor = { kind: 'closed' } | { kind: 'add' } | { kind: 'edit'; slot: Slot }

function messageOf(err: unknown, fallback: string): string {
  return err instanceof Error && err.message ? err.message : fallback
}

function formatDay(date: string): string {
  return new Date(`${date}T00:00:00Z`).toLocaleDateString(undefined, { weekday: 'short', day: 'numeric', month: 'short', timeZone: 'UTC' })
}

const hhmm = (time: string) => time.slice(0, 5)

export function DoctorSchedule() {
  const { session } = useAuth()
  const token = session?.token
  const doctorId = session?.doctorId
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [editor, setEditor] = useState<Editor>({ kind: 'closed' })
  const [removing, setRemoving] = useState<Slot | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const fetchSchedule = useCallback(async (authToken: string, id: string): Promise<LoadState> => {
    const [slots, appointments] = await Promise.all([listSlots(id, authToken), listAppointments(authToken)])
    return { kind: 'ready', slots, appointments }
  }, [])

  useEffect(() => {
    if (!token || !doctorId) return
    let cancelled = false
    fetchSchedule(token, doctorId)
      .then((next) => !cancelled && setState(next))
      .catch((err: unknown) => !cancelled && setState({ kind: 'error', message: messageOf(err, 'Could not load your schedule') }))
    return () => {
      cancelled = true
    }
  }, [token, doctorId, fetchSchedule])

  if (!token || !doctorId) {
    return (
      <section className="page">
        <h1>My schedule</h1>
        <p className="muted">Your login isn&rsquo;t linked to a doctor record yet. Ask the admin to link it.</p>
      </section>
    )
  }

  const today = localDate(new Date())
  const rows = state.kind === 'ready' ? buildSlotRows(state.slots, state.appointments, today) : []

  // Runs one change, then reloads so the list shows what the API holds.
  const run = async (work: () => Promise<string>): Promise<boolean> => {
    if (busy) return false
    setBusy(true)
    setActionError(null)
    setNotice(null)
    try {
      setNotice(await work())
      return true
    } catch (err) {
      setActionError(messageOf(err, 'Something went wrong. Try again.'))
      return false
    } finally {
      try {
        setState(await fetchSchedule(token, doctorId))
      } catch (err) {
        setActionError(messageOf(err, 'Could not refresh the list'))
      }
      setBusy(false)
    }
  }

  const save = async (form: SlotForm) => {
    const editing = editor.kind === 'edit' ? editor.slot : null
    const slot = {
      doctorId,
      date: form.date,
      startTime: `${form.start}:00`,
      endTime: `${form.end}:00`,
      isAvailable: editing?.isAvailable ?? true,
    }
    const ok = await run(async () => {
      if (editing) await updateSlot(editing.scheduleID, slot, token)
      else await addSlot(slot, token)
      return `${editing ? 'Saved' : 'Added'} ${formatDay(form.date)}, ${form.start} to ${form.end}.`
    })
    if (ok) setEditor({ kind: 'closed' })
  }

  const remove = async () => {
    if (!removing) return
    const ok = await run(async () => {
      await deleteSlot(removing.scheduleID, doctorId, token)
      return `Removed ${formatDay(removing.date)}, ${hhmm(removing.startTime)}.`
    })
    if (ok) setRemoving(null)
  }

  const open = (next: Editor) => {
    setEditor(next)
    setRemoving(null)
    setNotice(null)
    setActionError(null)
  }

  return (
    <section className="page">
      <div className="page-head">
        <h1>My schedule</h1>
        {notice && (
          <output className="notice">
            {notice}
          </output>
        )}
        {state.kind === 'ready' && editor.kind === 'closed' && (
          <button type="button" className="btn btn-primary btn-head" onClick={() => open({ kind: 'add' })}>
            Add slot
          </button>
        )}
      </div>

      {actionError && (
        <p className="error" role="alert">
          {actionError}
        </p>
      )}

      {state.kind === 'ready' && editor.kind !== 'closed' && (
        <SlotEditor
          key={editor.kind === 'edit' ? editor.slot.scheduleID : 'add'}
          editing={editor.kind === 'edit' ? editor.slot : null}
          slots={state.slots}
          today={today}
          busy={busy}
          onCancel={() => setEditor({ kind: 'closed' })}
          onSave={save}
        />
      )}

      {removing && (
        <div className="confirm confirm-danger" role="alertdialog" aria-label="Confirm removal">
          <span>
            <strong>
              Remove {formatDay(removing.date)}, {hhmm(removing.startTime)} to {hhmm(removing.endTime)}?
            </strong>{' '}
            Patients can no longer book it.
          </span>
          <div className="confirm-actions">
            <button type="button" className="btn btn-outline" onClick={() => setRemoving(null)} disabled={busy}>
              Keep it
            </button>
            <button type="button" className="btn btn-danger" onClick={remove} disabled={busy}>
              Remove
            </button>
          </div>
        </div>
      )}

      {state.kind === 'loading' && <p className="muted">Loading your schedule…</p>}
      {state.kind === 'error' && (
        <p className="error" role="alert">
          {state.message}
        </p>
      )}
      {state.kind === 'ready' && rows.length === 0 && (
        <div className="card">
          <p>No upcoming slots.</p>
          <p className="muted">Add one with Add slot. Patients can only book you inside a slot.</p>
        </div>
      )}
      {state.kind === 'ready' && rows.length > 0 && (
        <div className="table-wrap">
          <table className="table table-cards">
            <thead>
              <tr>
                <th scope="col">Date</th>
                <th scope="col">Start</th>
                <th scope="col">End</th>
                <th scope="col">Status</th>
                <th scope="col">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <SlotTableRow
                  key={row.slot.scheduleID}
                  row={row}
                  busy={busy}
                  onEdit={() => open({ kind: 'edit', slot: row.slot })}
                  onRemove={() => {
                    open({ kind: 'closed' })
                    setRemoving(row.slot)
                  }}
                />
              ))}
            </tbody>
          </table>
        </div>
      )}

      <p className="api-note">
        <strong>API:</strong> GET /Doctors/&#123;id&#125;/GetDoctorByIdAsync, GET /Appointments/GetAllAppointmentsAsync, POST
        /Doctors/AddSchedulesAsync, PUT /Doctors/UpdateSchedulesAsync, DELETE /Doctors/DeleteScheduleAsync.
      </p>
    </section>
  )
}

function SlotTableRow({
  row,
  busy,
  onEdit,
  onRemove,
}: Readonly<{ row: SlotRow; busy: boolean; onEdit: () => void; onRemove: () => void }>) {
  const { slot, appointments, canEdit, canRemove } = row
  return (
    <tr>
      <td className="cell-primary">
        <span className="strong">{formatDay(slot.date)}</span>
      </td>
      <td data-label="Start">{hhmm(slot.startTime)}</td>
      <td data-label="End">{hhmm(slot.endTime)}</td>
      <td data-label="Status">
        {appointments.length > 0 && (
          <>
            <span className="pill pill-bad">Booked</span>
            <span className="sub">{appointments.map((a) => a.patientName).join(', ')}</span>
          </>
        )}
        {appointments.length === 0 && slot.isAvailable && <span className="pill pill-ok">Free</span>}
        {appointments.length === 0 && !slot.isAvailable && <span className="pill pill-muted">Closed</span>}
      </td>
      <td className="cell-actions">
        <div className="row-actions">
          {canEdit && (
            <button type="button" className="btn btn-row" onClick={onEdit} disabled={busy}>
              Edit
            </button>
          )}
          {canRemove && (
            <button type="button" className="btn btn-row" onClick={onRemove} disabled={busy}>
              Remove
            </button>
          )}
        </div>
      </td>
    </tr>
  )
}

function SlotEditor({
  editing,
  slots,
  today,
  busy,
  onCancel,
  onSave,
}: Readonly<{
  editing: Slot | null
  slots: Slot[]
  today: string
  busy: boolean
  onCancel: () => void
  onSave: (form: SlotForm) => Promise<void>
}>) {
  const [form, setForm] = useState<SlotForm>(() =>
    editing ? { date: editing.date, start: hhmm(editing.startTime), end: hhmm(editing.endTime) } : { date: '', start: '', end: '' },
  )
  const [errors, setErrors] = useState<SlotErrors>({})
  const title = editing ? 'Edit slot' : 'Add slot'

  const field = (key: keyof SlotForm) => ({
    id: `slot-${key}`,
    value: form[key],
    'aria-invalid': errors[key] ? true : undefined,
    'aria-describedby': errors[key] ? `slot-${key}-error` : undefined,
    onChange: (e: { target: { value: string } }) => setForm((f) => ({ ...f, [key]: e.target.value })),
  })

  const error = (key: keyof SlotForm) =>
    errors[key] ? (
      <span id={`slot-${key}-error`} className="field-error">
        {errors[key]}
      </span>
    ) : null

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const found = validateSlot(form, slots, today, editing?.scheduleID)
    setErrors(found)
    if (Object.keys(found).length === 0) await onSave(form)
  }

  return (
    <form className="card form-card" onSubmit={submit} noValidate aria-label={title}>
      <h2>{title}</h2>
      <div className="form-grid">
        <label htmlFor="slot-date">
          <span>Date</span>
          <input {...field('date')} type="date" min={localDate(new Date(), 1)} />
          {error('date')}
        </label>
        <label htmlFor="slot-start">
          <span>Start</span>
          <input {...field('start')} type="time" />
          {error('start')}
        </label>
        <label htmlFor="slot-end">
          <span>End</span>
          <input {...field('end')} type="time" />
          {error('end')}
        </label>
      </div>
      <div className="form-actions">
        <button type="button" className="btn btn-outline" onClick={onCancel} disabled={busy}>
          Cancel
        </button>
        <button type="submit" className="btn btn-primary" disabled={busy}>
          {busy ? 'Saving…' : title}
        </button>
      </div>
    </form>
  )
}
