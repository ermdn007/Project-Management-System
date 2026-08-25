import { api } from '../../lib/api'
import type { EditorRole, TaskItem, TaskPayload } from './types'

export function getTasks(includeSubtasks?: boolean) {
  return api.get<TaskItem[]>('/api/tasks', { params: { includeSubtasks } })
}

export function getTask(id: number) {
  return api.get<TaskItem>(`/api/tasks/${id}`)
}

export function getSubtasks(parentId: number) {
  return api.get<TaskItem[]>(`/api/tasks/${parentId}/subtasks`)
}

export function createTask(payload: TaskPayload) {
  return api.post<TaskItem>('/api/tasks', payload)
}

export function updateTask(id: number, payload: TaskPayload) {
  return api.put<TaskItem>(`/api/tasks/${id}`, payload)
}

export function deleteTask(id: number) {
  return api.delete(`/api/tasks/${id}`)
}

export function setTaskEditors(id: number, editorGrants: { userId: number; role: EditorRole }[]) {
  return api.put<TaskItem>(`/api/tasks/${id}/editors`, { editorGrants })
}

export function setMyTaskResolution(id: number, isResolved: boolean, report?: string | null) {
  return api.put<TaskItem>(`/api/tasks/${id}/resolve/me`, { isResolved, report })
}

export function forceResolveTask(id: number, isResolved: boolean, report?: string | null) {
  return api.put<TaskItem>(`/api/tasks/${id}/resolve/force`, { isResolved, report })
}
