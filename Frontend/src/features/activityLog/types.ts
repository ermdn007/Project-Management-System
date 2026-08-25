export type ActivityCategory = 'Create' | 'Edit' | 'Rename' | 'Status' | 'Delete' | 'Resolve' | 'Import' | 'Export'

export interface ActivityLogEntry {
  id: number
  message: string
  category: ActivityCategory
  taskItemId: number | null
  taskTitle: string | null
  userId: number
  userDisplayName: string
  createdAt: string
}

export interface ActivityLogPage {
  items: ActivityLogEntry[]
  totalCount: number
}
