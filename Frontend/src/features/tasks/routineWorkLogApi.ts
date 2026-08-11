import { api, fileUrl } from '../../lib/api'
import type { Attachment, RoutineWorkLog, TaskNote } from './types'

export function getWorkLogs(taskId: number) {
  return api.get<RoutineWorkLog[]>(`/api/tasks/${taskId}/worklogs`)
}

export function createWorkLog(
  taskId: number,
  note: string,
  description: string | null,
  assigneeUserIds?: number[],
) {
  return api.post<RoutineWorkLog>(`/api/tasks/${taskId}/worklogs`, { note, description, assigneeUserIds })
}

export function updateWorkLog(
  taskId: number,
  id: number,
  note: string,
  description: string | null,
  assigneeUserIds?: number[],
) {
  return api.put<RoutineWorkLog>(`/api/tasks/${taskId}/worklogs/${id}`, { note, description, assigneeUserIds })
}

export function setMyLogResolution(taskId: number, id: number, isResolved: boolean, report: string | null) {
  return api.put<RoutineWorkLog>(`/api/tasks/${taskId}/worklogs/${id}/status/me`, { isResolved, report })
}

export function forceResolveLog(taskId: number, id: number, isResolved: boolean, report: string | null) {
  return api.put<RoutineWorkLog>(`/api/tasks/${taskId}/worklogs/${id}/status/force`, { isResolved, report })
}

export function deleteWorkLog(taskId: number, id: number) {
  return api.delete(`/api/tasks/${taskId}/worklogs/${id}`)
}

export function createLogNote(taskId: number, logId: number, content: string) {
  return api.post<TaskNote>(`/api/tasks/${taskId}/worklogs/${logId}/notes`, { content })
}

export function updateLogNote(taskId: number, logId: number, noteId: number, content: string) {
  return api.put<TaskNote>(`/api/tasks/${taskId}/worklogs/${logId}/notes/${noteId}`, { content })
}

export function deleteLogNote(taskId: number, logId: number, noteId: number) {
  return api.delete(`/api/tasks/${taskId}/worklogs/${logId}/notes/${noteId}`)
}

export function uploadLogNoteAttachments(taskId: number, logId: number, noteId: number, files: FileList) {
  const formData = new FormData()
  Array.from(files).forEach((file) => formData.append('files', file))
  return api.post<Attachment[]>(`/api/tasks/${taskId}/worklogs/${logId}/notes/${noteId}/attachments`, formData)
}

export function deleteLogNoteAttachment(taskId: number, logId: number, noteId: number, attachmentId: number) {
  return api.delete(`/api/tasks/${taskId}/worklogs/${logId}/notes/${noteId}/attachments/${attachmentId}`)
}

export function logNoteAttachmentDownloadUrl(taskId: number, logId: number, noteId: number, attachmentId: number) {
  return fileUrl(`/api/tasks/${taskId}/worklogs/${logId}/notes/${noteId}/attachments/${attachmentId}/download`)
}
