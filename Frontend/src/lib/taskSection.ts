export type TaskSection = 'table' | 'subtasks' | 'routine'

const SECTION_ELEMENT_IDS: Record<TaskSection, string> = {
  table: 'custom-table-section',
  subtasks: 'subtasks-section',
  routine: 'routine-section',
}

// Activity log / notification messages are built server-side from a small set of
// templates, so a substring check reliably tells us which part of the task page a
// given entry is actually about — no separate structured "target" field needed.
export function deriveTaskSection(message: string): TaskSection | null {
  if (message.includes('tablosu')) return 'table'
  if (message.includes('alt proje')) return 'subtasks'
  if (message.includes('günlük göre') || message.includes('günlük iş')) return 'routine'
  return null
}

export function scrollToTaskSection(section: TaskSection | null) {
  if (!section) return
  document.getElementById(SECTION_ELEMENT_IDS[section])?.scrollIntoView({ behavior: 'smooth', block: 'start' })
}
