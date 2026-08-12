import { api } from '../../lib/api'
import type { TrashItem, TrashItemType } from './types'

export function getTrash() {
  return api.get<TrashItem[]>('/api/trash')
}

const RESTORE_PATH: Record<TrashItemType, string> = {
  Task: 'tasks',
  RoutineWorkLog: 'worklogs',
  CustomSubTable: 'subtables',
  CustomTable: 'tables',
  TaskGeneralNote: 'generalnotes',
  TaskNote: 'lognotes',
}

export function restoreItem(type: TrashItemType, id: number) {
  return api.post(`/api/trash/${RESTORE_PATH[type]}/${id}/restore`)
}

export function purgeItem(type: TrashItemType, id: number) {
  return api.delete(`/api/trash/${RESTORE_PATH[type]}/${id}`)
}

export function emptyTrash() {
  return api.delete('/api/trash')
}
