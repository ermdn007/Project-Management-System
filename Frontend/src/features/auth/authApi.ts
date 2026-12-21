import { api } from '../../lib/api'
import type { Role } from '../../context/AuthContext'

export interface AuthResponse {
  token: string
  id: number
  email: string
  role: Role
}

export function login(email: string, password: string) {
  return api.post<AuthResponse>('/api/auth/login', { email, password })
}
