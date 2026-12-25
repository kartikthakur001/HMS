import { createContext } from 'react'
import type { Session } from './session'

export interface AuthValue {
  session: Session | null
  login: (email: string, password: string) => Promise<Session>
  logout: () => void
  startImpersonation: (userId: string) => Promise<Session>
  endImpersonation: () => void
}

export const AuthContext = createContext<AuthValue | null>(null)
