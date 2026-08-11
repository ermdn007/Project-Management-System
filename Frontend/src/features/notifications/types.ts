export type NotificationCategory = 'Assignment' | 'Permission' | 'Create' | 'Resolve' | 'Expiry' | 'Cancel'

export interface Notification {
  id: number
  message: string
  category: NotificationCategory
  relatedTaskId: number | null
  isRead: boolean
  createdAt: string
}
