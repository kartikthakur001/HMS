// The invite email links to /set-password#token=...; the part after '#' is never sent to a server.
export function readInviteToken(hash: string): string {
  return new URLSearchParams(hash.replace(/^#/, '')).get('token') ?? ''
}

export interface NewPasswordErrors {
  password?: string
  confirmPassword?: string
}

// Same limits as SetPasswordCommandValidator.
export function validateNewPassword(password: string, confirmPassword: string): NewPasswordErrors {
  const errors: NewPasswordErrors = {}
  if (password.length < 7) errors.password = 'Password must be at least 7 characters.'
  else if (password.length > 128) errors.password = 'Password must be at most 128 characters.'
  if (confirmPassword !== password) errors.confirmPassword = 'The passwords don\u2019t match.'
  return errors
}
