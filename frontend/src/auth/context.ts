import { createContext } from 'react'
import type { SignUpRequest } from './signupForm'
import type { Session } from './session'

export interface AuthValue {
  session: Session | null
  login: (email: string, password: string) => Promise<Session>
  signUp: (request: SignUpRequest) => Promise<Session>
  changePassword: (currentPassword: string, newPassword: string) => Promise<void>
  logout: () => void
  startImpersonation: (userId: string) => Promise<Session>
  endImpersonation: () => void
}

export const AuthContext = createContext<AuthValue | null>(null)
