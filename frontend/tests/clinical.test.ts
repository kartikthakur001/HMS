import assert from 'node:assert/strict'
import { test } from 'node:test'
import { medicinesError, nextSteps, recordError } from '../src/doctor/clinical.ts'

test('a medical record needs every field', () => {
  const record = { diagnosis: 'Angina', treatment: 'Aspirin', testResults: 'ECG normal', dateOfVisit: '2026-12-28' }
  assert.equal(recordError(record), null)
  assert.notEqual(recordError({ ...record, testResults: ' ' }), null)
})

test('a prescription needs names and no repeated line', () => {
  assert.equal(medicinesError([{ medicine: 'Aspirin', dosageInstructions: 1 }, { medicine: 'Aspirin', dosageInstructions: 5 }]), null)
  assert.notEqual(medicinesError([{ medicine: '', dosageInstructions: 1 }]), null)
  assert.notEqual(medicinesError([{ medicine: 'Aspirin', dosageInstructions: 1 }, { medicine: 'aspirin ', dosageInstructions: 1 }]), null)
})

test('a visit moves forward one step at a time', () => {
  assert.deepEqual(nextSteps('Booked').map((s) => s.status), ['Waiting', 'Noshow'])
  assert.deepEqual(nextSteps('InConsultation').map((s) => s.status), ['Gone'])
  assert.deepEqual(nextSteps('Cancelled'), [])
})
