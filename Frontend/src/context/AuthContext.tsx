import { createContext, useContext, useState, type ReactNode } from 'react'

export type Role = 'Admin' | 'TamYetki' | 'CalismaYetkisi' | 'Ziyaretci'

interface AuthContextValue {
  token: string | null
  userId: number | null
  email: string | null
  role: Role | null
  isAdmin: boolean
  isFullAccess: boolean
  isWorkAccess: boolean
  isVisitor: boolean
  canManageContent: boolean
  login: (token: string, userId: number, email: string, role: Role) => void
  logout: () => void
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('token'))
  const [userId, setUserId] = useState<number | null>(() => {
    const stored = localStorage.getItem('userId')
    return stored ? Number(stored) : null
  })
  const [email, setEmail] = useState<string | null>(() => localStorage.getItem('email'))
  const [role, setRole] = useState<Role | null>(() => localStorage.getItem('role') as Role | null)

  function login(newToken: string, newUserId: number, newEmail: string, newRole: Role) {
    localStorage.setItem('token', newToken)
    localStorage.setItem('userId', String(newUserId))
    localStorage.setItem('email', newEmail)
    localStorage.setItem('role', newRole)
    localStorage.removeItem('canCreate')
    setToken(newToken)
    setUserId(newUserId)
    setEmail(newEmail)
    setRole(newRole)
  }

  function logout() {
    localStorage.removeItem('token')
    localStorage.removeItem('userId')
    localStorage.removeItem('email')
    localStorage.removeItem('role')
    setToken(null)
    setUserId(null)
    setEmail(null)
    setRole(null)
  }

  const isAdmin = role === 'Admin'
  const isFullAccess = role === 'TamYetki'
  const isWorkAccess = role === 'CalismaYetkisi'
  const isVisitor = role === 'Ziyaretci'
  const canManageContent = isAdmin || isFullAccess

  return (
    <AuthContext.Provider
      value={{ token, userId, email, role, isAdmin, isFullAccess, isWorkAccess, isVisitor, canManageContent, login, logout }}
    >
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider')
  }
  return context
}
