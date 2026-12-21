import { api } from '../../lib/api'
import type { Role } from '../../context/AuthContext'
import type { UserPermission, UserSummary } from '../tasks/types'

export interface UserDataExport {
  id: number
  email: string
  firstName: string | null
  lastName: string | null
  role: Role
  createdAt: string
  phoneNumbers: string[]
  contactEmails: string[]
  activityLog: { message: string; category: string; createdAt: string }[]
}

export interface CreateUserInput {
  email: string
  password: string
  firstName: string
  lastName: string
  phone: string
  role: Role
}

export function createUser(input: CreateUserInput) {
  return api.post<UserPermission>('/api/users', input)
}

export function getUsers() {
  return api.get<UserSummary[]>('/api/users')
}

export function getUserPermissions() {
  return api.get<UserPermission[]>('/api/users/permissions')
}

export function setUserPermission(id: number, role: Role) {
  return api.patch<UserPermission>(`/api/users/${id}/permissions`, { role })
}

export function setTemporaryPermission(id: number, role: Role, expiresAt: string) {
  return api.post<UserPermission>(`/api/users/${id}/temporary-permission`, { role, expiresAt })
}

export function cancelTemporaryPermission(id: number) {
  return api.delete<UserPermission>(`/api/users/${id}/temporary-permission`)
}

export function anonymizeUser(id: number) {
  return api.post<UserPermission>(`/api/users/${id}/anonymize`)
}

export function exportUserData(id: number) {
  return api.get<UserDataExport>(`/api/users/${id}/export`)
}
