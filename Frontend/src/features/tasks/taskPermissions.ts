import type { Role } from '../../context/AuthContext'
import type { TaskItem } from './types'

export function canEditTask(task: TaskItem, role: Role | null, userId: number | null): boolean {
  if (role === 'Admin' || role === 'TamYetki') {
    return true
  }
  // "Yetkilendir" ile bu göreve özel olarak elde edilen yetki, kişinin genel rolünden
  // (Çalışma Yetkisi ya da Ziyaretçi olabilir) bağımsız çalışır — backend de aynı kuralı
  // uyguluyor (TasksService.UpdateAsync).
  return task.createdByUserId === userId || task.editorGrants.some((g) => g.user.id === userId)
}

// Sütun adı değiştirmek yapısal bir işlem: Admin/Tam Yetki her zaman, görevi oluşturan
// her zaman, editörler ise sadece bu görevde Tam Yetki seviyesinde yetkilendirildiyse
// (CustomTableService.EnsureCanRenameColumnsAsync ile aynı kural).
export function canRenameTableColumns(task: TaskItem, role: Role | null, userId: number | null): boolean {
  if (role === 'Admin' || role === 'TamYetki') {
    return true
  }
  if (task.createdByUserId === userId) {
    return true
  }
  const grant = task.editorGrants.find((g) => g.user.id === userId)
  return grant?.role === 'TamYetki'
}
