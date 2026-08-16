export interface Tag {
  id: number
  name: string
  color: string | null
}

export interface TagReportTaskBreakdown {
  taskId: number
  taskTitle: string
  count: number
}

export interface TagReportItem {
  tagId: number
  tagName: string
  color: string | null
  totalCount: number
  byTask: TagReportTaskBreakdown[]
}
