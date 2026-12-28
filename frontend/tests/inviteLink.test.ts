import assert from 'node:assert/strict'
import { test } from 'node:test'
import { readInviteToken, validateNewPassword } from '../src/auth/inviteLink.ts'

test('the token is read from the fragment', () => {
  assert.equal(readInviteToken('#token=abc123.x-y_z'), 'abc123.x-y_z')
  assert.equal(readInviteToken(''), '')
})

test('the new password must be long enough and typed twice', () => {
  assert.deepEqual(validateNewPassword('longenough', 'longenough'), {})
  assert.ok(validateNewPassword('short', 'short').password)
  assert.ok(validateNewPassword('longenough', 'different').confirmPassword)
})
