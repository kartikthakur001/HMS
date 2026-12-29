import assert from 'node:assert/strict'
import { test } from 'node:test'
import { readLinkToken, validateChangePassword, validateNewPassword } from '../src/auth/inviteLink.ts'

test('the token is read from the fragment', () => {
  assert.equal(readLinkToken('#token=abc123.x-y_z'), 'abc123.x-y_z')
  assert.equal(readLinkToken(''), '')
})

test('the new password must be long enough and typed twice', () => {
  assert.deepEqual(validateNewPassword('longenough', 'longenough'), {})
  assert.ok(validateNewPassword('short', 'short').password)
  assert.ok(validateNewPassword('longenough', 'different').confirmPassword)
})

test('changing a password needs the current one, and a different new one', () => {
  assert.deepEqual(validateChangePassword('old password', 'new password', 'new password'), {})
  assert.ok(validateChangePassword('', 'new password', 'new password').currentPassword)
  assert.ok(validateChangePassword('same password', 'same password', 'same password').password)
})
