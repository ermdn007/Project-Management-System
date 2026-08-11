import { api } from '../../lib/api'
import type { Notification } from './types'

export function getNotifications() {
  return api.get<Notification[]>('/api/notifications')
}

export function getUnreadCount() {
  return api.get<number>('/api/notifications/unread-count')
}

export function markAllRead() {
  return api.post('/api/notifications/mark-read')
}
