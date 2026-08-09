import type { Role } from '../../context/AuthContext'
import type { TaskItem } from './types'

export function canEditTask(task: TaskItem, role: Role | null, userId: number | null): boolean {
  if (role === 'Admin' || role === 'TamYetki') {
    return true
  }
  if (role === 'CalismaYetkisi') {
    return task.createdByUserId === userId || task.editors.some((e) => e.id === userId)
  }
  return false
}
