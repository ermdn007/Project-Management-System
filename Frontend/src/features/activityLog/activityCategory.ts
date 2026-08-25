import { CheckCircle2, Download, Pencil, Plus, RefreshCw, Tag, Trash2, Upload, type LucideIcon } from 'lucide-react'
import type { ActivityCategory } from './types'

interface CategoryStyle {
  icon: LucideIcon
  color: string
  label: string
}

export const ACTIVITY_CATEGORY_STYLES: Record<ActivityCategory, CategoryStyle> = {
  Create: { icon: Plus, color: '#16a34a', label: 'Oluşturma' },
  Edit: { icon: Pencil, color: '#2563eb', label: 'Değer değişikliği' },
  Rename: { icon: Tag, color: '#8b5cf6', label: 'Yeniden adlandırma' },
  Status: { icon: RefreshCw, color: '#d97706', label: 'Durum değişikliği' },
  Delete: { icon: Trash2, color: '#e11d48', label: 'Silme' },
  Resolve: { icon: CheckCircle2, color: '#0d9488', label: 'Sonuçlandırma' },
  Import: { icon: Upload, color: '#4f46e5', label: 'İçe aktarma' },
  Export: { icon: Download, color: '#0891b2', label: 'Dışa aktarma' },
}
