import { api } from '../../lib/api'
import type { Status } from './types'

export function getStatuses() {
  return api.get<Status[]>('/api/statuses')
}

export function createStatus(name: string) {
  return api.post<Status>('/api/statuses', { name })
}

export function updateStatus(id: number, name: string) {
  return api.put<Status>(`/api/statuses/${id}`, { name })
}

export function deleteStatus(id: number) {
  return api.delete(`/api/statuses/${id}`)
}

export function setStatusColor(id: number, color: string | null) {
  return api.put<Status>(`/api/statuses/${id}/color`, { color })
}
