import { useCallback, useState, type FormEvent } from 'react'
import { useParams } from 'react-router'
import { addMedicalRecord, addPrescription, getPatient, type MedicalRecord } from '../api/records'
import { useAuth } from '../auth/useAuth'
import { DOSAGES, medicinesError, recordError, type MedicineRow } from '../doctor/clinical'
import { localDate } from '../doctor/schedule'
import { RecordSummary } from '../shared/RecordSummary'
import { ErrorText, Loaded, PageHead } from '../shared/ui'
import { useAction } from '../shared/useAction'
import { useLoad } from '../shared/useLoad'

type Editor = 'record' | 'prescription' | null

interface FormProps<T> {
  busy: boolean
  onCancel: () => void
  onSave: (value: T) => Promise<void>
}

export function PatientRecordPage() {
  const { patientId = '' } = useParams()
  const { session } = useAuth()
  const token = session?.token ?? ''
  const doctorId = session?.doctorId ?? ''
  const load = useCallback(() => getPatient(patientId, token), [patientId, token])
  const { state, reload } = useLoad(load, 'Could not load this record')
  const { busy, notice, error, run, clear } = useAction(reload)
  const [editor, setEditor] = useState<Editor>(null)

  const open = (next: Editor) => {
    clear()
    setEditor(next)
  }

  const save = async (work: () => Promise<void>, done: string) => {
    const saved = await run(async () => {
      await work()
      return done
    })
    if (saved) setEditor(null)
  }

  return (
    <section className="page">
      <PageHead title={state.kind === 'ready' ? (state.data.name ?? 'Patient') : 'Patient record'} notice={notice} />
      <ErrorText message={error} />
      {editor === 'record' && (
        <RecordForm busy={busy} onCancel={() => open(null)} onSave={(record) => save(() => addMedicalRecord(patientId, record, token), 'Medical record saved')} />
      )}
      {editor === 'prescription' && (
        <PrescriptionForm
          busy={busy}
          onCancel={() => open(null)}
          onSave={(medicineDetails) =>
            save(() => addPrescription({ patientID: patientId, doctorId, dateIssued: localDate(new Date()), medicineDetails }, token), 'Prescription saved')
          }
        />
      )}
      <Loaded state={state}>
        {(record) => (
          <>
            {editor === null && (
              <div className="chips">
                <button type="button" className="btn btn-primary" onClick={() => open('record')}>
                  Add medical record
                </button>
                <button type="button" className="btn btn-primary" onClick={() => open('prescription')}>
                  Add prescription
                </button>
              </div>
            )}
            <RecordSummary record={record} />
            <p className="muted">Only the latest record and prescription are kept: a new one replaces the old.</p>
          </>
        )}
      </Loaded>
    </section>
  )
}

function FormActions({ busy, onCancel }: Readonly<{ busy: boolean; onCancel: () => void }>) {
  return (
    <div className="form-actions">
      <button type="button" className="btn btn-outline" onClick={onCancel} disabled={busy}>
        Cancel
      </button>
      <button type="submit" className="btn btn-primary" disabled={busy}>
        {busy ? 'Saving…' : 'Save'}
      </button>
    </div>
  )
}

const RECORD_FIELDS = [
  ['diagnosis', 'Diagnosis'],
  ['treatment', 'Treatment'],
  ['testResults', 'Test results'],
] as const

function RecordForm({ busy, onCancel, onSave }: Readonly<FormProps<MedicalRecord>>) {
  const [record, setRecord] = useState<MedicalRecord>(() => ({ diagnosis: '', treatment: '', testResults: '', dateOfVisit: localDate(new Date()) }))
  const [problem, setProblem] = useState<string | null>(null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const found = recordError(record)
    setProblem(found)
    if (!found) await onSave(record)
  }

  return (
    <form className="card form-card" onSubmit={submit} noValidate>
      <h2>Medical record</h2>
      <label htmlFor="record-date">
        <span>Date of visit</span>{' '}
        <input id="record-date" type="date" value={record.dateOfVisit} onChange={(e) => setRecord({ ...record, dateOfVisit: e.target.value })} />
      </label>
      {RECORD_FIELDS.map(([key, label]) => (
        <label key={key} htmlFor={`record-${key}`}>
          <span>{label}</span>{' '}
          <textarea id={`record-${key}`} rows={2} value={record[key]} onChange={(e) => setRecord({ ...record, [key]: e.target.value })} />
        </label>
      ))}
      <ErrorText message={problem} />
      <FormActions busy={busy} onCancel={onCancel} />
    </form>
  )
}

const newRow = () => ({ key: crypto.randomUUID(), medicine: '', dosageInstructions: 1 })

function PrescriptionForm({ busy, onCancel, onSave }: Readonly<FormProps<MedicineRow[]>>) {
  const [rows, setRows] = useState(() => [newRow()])
  const [problem, setProblem] = useState<string | null>(null)
  const change = (key: string, patch: Partial<MedicineRow>) => setRows((current) => current.map((r) => (r.key === key ? { ...r, ...patch } : r)))

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const found = medicinesError(rows)
    setProblem(found)
    if (!found) await onSave(rows.map((r) => ({ medicine: r.medicine.trim(), dosageInstructions: r.dosageInstructions })))
  }

  return (
    <form className="card form-card" onSubmit={submit} noValidate>
      <h2>Prescription</h2>
      {rows.map((row, index) => (
        <div key={row.key} className="form-grid">
          <label htmlFor={`medicine-${row.key}`}>
            <span>Medicine {index + 1}</span>{' '}
            <input id={`medicine-${row.key}`} value={row.medicine} onChange={(e) => change(row.key, { medicine: e.target.value })} />
          </label>
          <label htmlFor={`dosage-${row.key}`}>
            <span>Dosage</span>{' '}
            <select id={`dosage-${row.key}`} value={row.dosageInstructions} onChange={(e) => change(row.key, { dosageInstructions: Number(e.target.value) })}>
              {DOSAGES.map((d) => (
                <option key={d.value} value={d.value}>
                  {d.label}
                </option>
              ))}
            </select>
          </label>
          {rows.length > 1 && (
            <button type="button" className="btn btn-row" onClick={() => setRows(rows.filter((r) => r.key !== row.key))}>
              Remove line
            </button>
          )}
        </div>
      ))}
      <button type="button" className="btn btn-outline btn-link" onClick={() => setRows([...rows, newRow()])}>
        Add another medicine
      </button>
      <ErrorText message={problem} />
      <FormActions busy={busy} onCancel={onCancel} />
    </form>
  )
}
