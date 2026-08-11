import { CheckCircle2, Clock, Plus, Shield, UserPlus, XCircle, type LucideIcon } from 'lucide-react'
import type { NotificationCategory } from './types'

interface CategoryStyle {
  icon: LucideIcon
  color: string
}

export const NOTIFICATION_CATEGORY_STYLES: Record<NotificationCategory, CategoryStyle> = {
  Assignment: { icon: UserPlus, color: '#2563eb' },
  Permission: { icon: Shield, color: '#8b5cf6' },
  Create: { icon: Plus, color: '#16a34a' },
  Resolve: { icon: CheckCircle2, color: '#0d9488' },
  Expiry: { icon: Clock, color: '#d97706' },
  Cancel: { icon: XCircle, color: '#e11d48' },
}
