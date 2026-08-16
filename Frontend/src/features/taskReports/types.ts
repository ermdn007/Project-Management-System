import type { CustomTable } from '../customtable/types'
import type { RoutineWorkLog, TaskItem } from '../tasks/types'
import type { Tag } from '../tags/types'

export interface TaskReportContent {
  task: TaskItem
  table: CustomTable | null
  workLogs: RoutineWorkLog[] | null
  usedTags: Tag[]
}

export interface TaskReportSummary {
  id: number
  taskId: number | null
  taskTitle: string
  isRoutine: boolean
  generatedAt: string
  generatedByName: string
}

export interface TaskReportDetail extends TaskReportSummary {
  content: TaskReportContent
}
