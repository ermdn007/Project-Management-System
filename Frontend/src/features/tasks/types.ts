import i18n from '../../i18n'

export type Priority = 'Dusuk' | 'Orta' | 'Yuksek'

export const PRIORITY_LABEL_KEYS: Record<Priority, string> = {
  Dusuk: 'taskPriority.low',
  Orta: 'taskPriority.medium',
  Yuksek: 'taskPriority.high',
}

export const PRIORITY_LABELS: Record<Priority, string> = {
  get Dusuk() {
    return i18n.t(PRIORITY_LABEL_KEYS.Dusuk)
  },
  get Orta() {
    return i18n.t(PRIORITY_LABEL_KEYS.Orta)
  },
  get Yuksek() {
    return i18n.t(PRIORITY_LABEL_KEYS.Yuksek)
  },
}

export interface Status {
  id: number
  name: string
  order: number
  color: string | null
}

export interface UserSummary {
  id: number
  email: string
  firstName: string | null
  lastName: string | null
  role: 'Admin' | 'TamYetki' | 'CalismaYetkisi' | 'Ziyaretci'
}

export interface UserPermission {
  id: number
  email: string
  firstName: string | null
  lastName: string | null
  role: 'Admin' | 'TamYetki' | 'CalismaYetkisi' | 'Ziyaretci'
  previousRole: 'Admin' | 'TamYetki' | 'CalismaYetkisi' | 'Ziyaretci' | null
  temporaryRoleExpiresAt: string | null
  anonymizedAt: string | null
}

export interface ResolutionEntry {
  userId: number
  userName: string
  isResolved: boolean
  report: string | null
  resolvedAt: string | null
}

/** A "Yetkilendir" grant is always scoped to one task — it never touches the user's global role. */
export type EditorRole = 'TamYetki' | 'CalismaYetkisi'

export interface EditorGrant {
  user: UserSummary
  role: EditorRole
}

export interface TaskItem {
  id: number
  title: string
  status: Status
  priority: Priority
  startDate: string | null
  endDate: string | null
  assignees: UserSummary[]
  createdAt: string
  createdByUserId: number | null
  parentTaskId: number | null
  isRoutine: boolean
  requester: UserSummary | null
  description: string | null
  dutyDescription: string | null
  editorGrants: EditorGrant[]
  isResolved: boolean
  resultNote: string | null
  resolvedAt: string | null
  resolvedBy: UserSummary | null
  reopenedAt: string | null
  reopenedBy: UserSummary | null
  resolutions: ResolutionEntry[]
  isPrivate: boolean
}

export interface TaskPayload {
  title: string
  statusId: number
  priority: Priority
  startDate: string | null
  endDate: string | null
  assigneeUserIds: number[]
  parentTaskId?: number
  isRoutine?: boolean
  requesterUserId?: number | null
  description?: string | null
  dutyDescription?: string | null
  editorGrants?: { userId: number; role: EditorRole }[]
  isPrivate?: boolean
}

export interface RoutineWorkLog {
  id: number
  note: string
  description: string | null
  isResolved: boolean
  resultNote: string | null
  createdAt: string
  resolvedAt: string | null
  createdByUserId: number | null
  createdByName: string | null
  resolvedByUserId: number | null
  resolvedByName: string | null
  reopenedAt: string | null
  reopenedByUserId: number | null
  reopenedByName: string | null
  assignees: UserSummary[]
  resolutions: ResolutionEntry[]
  notes: TaskNote[]
}

export interface Attachment {
  id: number
  fileName: string
  contentType: string
  sizeBytes: number
  createdAt: string
  uploadedByName: string
}

export interface TaskNote {
  id: number
  content: string
  createdAt: string
  updatedAt: string | null
  createdByUserId: number
  createdByName: string
  attachments: Attachment[]
}
