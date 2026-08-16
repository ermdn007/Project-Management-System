import { api } from '../../lib/api'
import type { TaskReportDetail, TaskReportSummary } from './types'

export function generateTaskReport(taskId: number) {
  return api.post<TaskReportDetail>(`/api/tasks/${taskId}/reports`)
}

export function getReportHistory() {
  return api.get<TaskReportSummary[]>('/api/reports')
}

export function getReport(id: number) {
  return api.get<TaskReportDetail>(`/api/reports/${id}`)
}
