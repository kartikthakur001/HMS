import type { PatientRecord } from '../api/records'
import { BLOOD_TYPES } from '../patient/profile'
import { formatDateOfBirth } from '../admin/patients'
import { formatDay } from './format'

// A patient's details, latest medical record and latest prescription, as the patient and their doctor see them.
export function RecordSummary({ record }: Readonly<{ record: PatientRecord }>) {
  const fields: [string, string | null][] = [
    ['Date of birth', formatDateOfBirth(record.dateOfBirth)],
    ['Gender', record.gender],
    ['Phone', record.contactNumber],
    ['Email', record.email],
    ['Address', record.address],
    ['Emergency contact', record.emergencyContact],
    ['Blood type', BLOOD_TYPES[record.bloodType] ?? null],
    ['Allergies', record.allergies],
    ['Medical history', record.medicalHistory],
  ]
  const { medicalRecord, prescription } = record

  return (
    <>
      <dl className="card details">
        {fields.map(([label, value]) => (
          <div key={label}>
            <dt>{label}</dt>
            <dd>{value || '—'}</dd>
          </div>
        ))}
      </dl>
      <div className="card-grid">
        <div className="card stack">
          <span className="eyebrow">Latest medical record</span>
          {medicalRecord ? (
            <>
              <strong>{formatDay(medicalRecord.dateOfVisit)}</strong>
              <span>Diagnosis: {medicalRecord.diagnosis}</span>
              <span>Treatment: {medicalRecord.treatment}</span>
              <span>Tests: {medicalRecord.testResults}</span>
            </>
          ) : (
            <span className="muted">None yet.</span>
          )}
        </div>
        <div className="card stack">
          <span className="eyebrow">Latest prescription</span>
          {prescription?.medicineDetails?.length ? (
            <>
              <strong>{formatDay(prescription.dateIssued)}</strong>
              {prescription.medicineDetails.map((line) => (
                <span key={`${line.medicine}-${line.dosageInstructions}`}>
                  {line.medicine} · {line.dosageInstructions}
                </span>
              ))}
            </>
          ) : (
            <span className="muted">None yet.</span>
          )}
        </div>
      </div>
    </>
  )
}
