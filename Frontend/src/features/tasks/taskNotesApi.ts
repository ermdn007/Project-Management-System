import { api, fileUrl } from '../../lib/api'
import type { Attachment, TaskNote } from './types'

export function getNotes(taskId: number) {
  return api.get<TaskNote[]>(`/api/tasks/${taskId}/notes`)
}

export function createNote(taskId: number, content: string) {
  return api.post<TaskNote>(`/api/tasks/${taskId}/notes`, { content })
}

export function updateNote(taskId: number, id: number, content: string) {
  return api.put<TaskNote>(`/api/tasks/${taskId}/notes/${id}`, { content })
}

export function deleteNote(taskId: number, id: number) {
  return api.delete(`/api/tasks/${taskId}/notes/${id}`)
}

export function uploadAttachments(taskId: number, noteId: number, files: FileList) {
  const formData = new FormData()
  Array.from(files).forEach((file) => formData.append('files', file))
  return api.post<Attachment[]>(`/api/tasks/${taskId}/notes/${noteId}/attachments`, formData)
}

export function deleteAttachment(taskId: number, noteId: number, attachmentId: number) {
  return api.delete(`/api/tasks/${taskId}/notes/${noteId}/attachments/${attachmentId}`)
}

export function attachmentDownloadUrl(taskId: number, noteId: number, attachmentId: number) {
  return fileUrl(`/api/tasks/${taskId}/notes/${noteId}/attachments/${attachmentId}/download`)
}
