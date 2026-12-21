import { CheckCircle2, Download, Pencil, Plus, RefreshCw, Tag, Trash2, Upload, type LucideIcon } from 'lucide-react'
import i18n from '../../i18n'
import type { ActivityCategory } from './types'

interface CategoryStyle {
  icon: LucideIcon
  color: string
  label: string
}

export const ACTIVITY_CATEGORY_LABEL_KEYS: Record<ActivityCategory, string> = {
  Create: 'activityLog.categories.create',
  Edit: 'activityLog.categories.edit',
  Rename: 'activityLog.categories.rename',
  Status: 'activityLog.categories.status',
  Delete: 'activityLog.categories.delete',
  Resolve: 'activityLog.categories.resolve',
  Import: 'activityLog.categories.import',
  Export: 'activityLog.categories.export',
}

// Labels resolve the current language at access time (during render), so language
// switches update existing callers that destructure the style object.
export const ACTIVITY_CATEGORY_STYLES: Record<ActivityCategory, CategoryStyle> = {
  Create: {
    icon: Plus,
    color: '#16a34a',
    get label() {
      return i18n.t(ACTIVITY_CATEGORY_LABEL_KEYS.Create)
    },
  },
  Edit: {
    icon: Pencil,
    color: '#2563eb',
    get label() {
      return i18n.t(ACTIVITY_CATEGORY_LABEL_KEYS.Edit)
    },
  },
  Rename: {
    icon: Tag,
    color: '#8b5cf6',
    get label() {
      return i18n.t(ACTIVITY_CATEGORY_LABEL_KEYS.Rename)
    },
  },
  Status: {
    icon: RefreshCw,
    color: '#d97706',
    get label() {
      return i18n.t(ACTIVITY_CATEGORY_LABEL_KEYS.Status)
    },
  },
  Delete: {
    icon: Trash2,
    color: '#e11d48',
    get label() {
      return i18n.t(ACTIVITY_CATEGORY_LABEL_KEYS.Delete)
    },
  },
  Resolve: {
    icon: CheckCircle2,
    color: '#0d9488',
    get label() {
      return i18n.t(ACTIVITY_CATEGORY_LABEL_KEYS.Resolve)
    },
  },
  Import: {
    icon: Upload,
    color: '#4f46e5',
    get label() {
      return i18n.t(ACTIVITY_CATEGORY_LABEL_KEYS.Import)
    },
  },
  Export: {
    icon: Download,
    color: '#0891b2',
    get label() {
      return i18n.t(ACTIVITY_CATEGORY_LABEL_KEYS.Export)
    },
  },
}
