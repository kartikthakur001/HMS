// The invite and reset emails link to /set-password and /reset-password with #token=...; the part after '#' is never sent to a server.
export function readLinkToken(hash: string): string {
  return new URLSearchParams(hash.replace(/^#/, '')).get('token') ?? ''
}

export interface NewPasswordErrors {
  password?: string
  confirmPassword?: string
}

// Same limits as PasswordRules on the API.
export function validateNewPassword(password: string, confirmPassword: string): NewPasswordErrors {
  const errors: NewPasswordErrors = {}
  if (password.length < 7) errors.password = 'Password must be at least 7 characters.'
  else if (password.length > 128) errors.password = 'Password must be at most 128 characters.'
  if (confirmPassword !== password) errors.confirmPassword = 'The passwords don\u2019t match.'
  return errors
}

export interface ChangePasswordErrors extends NewPasswordErrors {
  currentPassword?: string
}

// Same rules as ChangePasswordCommandValidator.
export function validateChangePassword(currentPassword: string, password: string, confirmPassword: string): ChangePasswordErrors {
  const errors: ChangePasswordErrors = validateNewPassword(password, confirmPassword)
  if (!currentPassword) errors.currentPassword = 'Enter your current password.'
  else if (!errors.password && password === currentPassword) errors.password = 'Choose a password that\u2019s different from the current one.'
  return errors
}
