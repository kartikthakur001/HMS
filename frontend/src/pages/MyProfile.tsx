import { useCallback, useState, type FormEvent } from 'react'
import { getPatient, updatePatient, type PatientRecord } from '../api/records'
import { useAuth } from '../auth/useAuth'
import { BLOOD_TYPES, formFrom, validateDetails, type DetailsErrors, type DetailsForm } from '../patient/profile'
import { RecordSummary } from '../shared/RecordSummary'
import { ErrorText, Loaded, PageHead } from '../shared/ui'
import { useAction } from '../shared/useAction'
import { useLoad } from '../shared/useLoad'

const TEXT_FIELDS: [keyof DetailsForm, string][] = [
  ['name', 'Name'],
  ['contactNumber', 'Phone'],
  ['address', 'Address'],
  ['emergencyContact', 'Emergency contact phone'],
  ['allergies', 'Allergies'],
]

export function MyProfile() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const patientId = session?.patientId ?? ''
  const load = useCallback(async () => {
    if (!patientId) throw new Error('Your login isn’t linked to a patient record yet. Ask the admin to link it.')
    return getPatient(patientId, token)
  }, [patientId, token])
  const { state, reload } = useLoad(load, 'Could not load your profile')
  const { busy, notice, error, run, clear } = useAction(reload)
  const [editing, setEditing] = useState(false)

  return (
    <section className="page">
      <PageHead title="My profile" notice={notice}>
        {state.kind === 'ready' && !editing && (
          <button
            type="button"
            className="btn btn-primary btn-head"
            onClick={() => {
              clear()
              setEditing(true)
            }}
          >
            Edit details
          </button>
        )}
      </PageHead>
      <ErrorText message={error} />
      <Loaded state={state}>
        {(record) =>
          editing ? (
            <DetailsEditor
              record={record}
              busy={busy}
              onCancel={() => setEditing(false)}
              onSave={async (form) => {
                const saved = await run(async () => {
                  await updatePatient(patientId, form, token)
                  return 'Saved'
                })
                if (saved) setEditing(false)
              }}
            />
          ) : (
            <RecordSummary record={record} />
          )
        }
      </Loaded>
    </section>
  )
}

function DetailsEditor({
  record,
  busy,
  onCancel,
  onSave,
}: Readonly<{ record: PatientRecord; busy: boolean; onCancel: () => void; onSave: (form: DetailsForm) => Promise<void> }>) {
  const [form, setForm] = useState(() => formFrom(record))
  const [errors, setErrors] = useState<DetailsErrors>({})
  const change = (key: keyof DetailsForm, value: string) => setForm((current) => ({ ...current, [key]: value }))

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const found = validateDetails(form)
    setErrors(found)
    if (Object.keys(found).length === 0) await onSave(form)
  }

  return (
    <form className="card form-card" onSubmit={submit} noValidate>
      <div className="form-grid">
        {TEXT_FIELDS.map(([key, label]) => (
          <label key={key} htmlFor={`profile-${key}`}>
            <span>{label}</span>{' '}
            <input id={`profile-${key}`} value={form[key]} aria-invalid={errors[key] ? true : undefined} onChange={(e) => change(key, e.target.value)} />
            {errors[key] && <span className="field-error">{errors[key]}</span>}
          </label>
        ))}
        <label htmlFor="profile-blood">
          <span>Blood type</span>{' '}
          <select id="profile-blood" value={form.bloodType} onChange={(e) => change('bloodType', e.target.value)}>
            <option value="">Not known</option>
            {Object.entries(BLOOD_TYPES).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </select>
        </label>
      </div>
      <div className="form-actions">
        <button type="button" className="btn btn-outline" onClick={onCancel} disabled={busy}>
          Cancel
        </button>
        <button type="submit" className="btn btn-primary" disabled={busy}>
          {busy ? 'Saving…' : 'Save'}
        </button>
      </div>
    </form>
  )
}
