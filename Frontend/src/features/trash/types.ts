export type TrashItemType = 'Task' | 'RoutineWorkLog' | 'CustomSubTable' | 'CustomTable' | 'TaskGeneralNote' | 'TaskNote'

export interface TrashItem {
  type: TrashItemType
  id: number
  title: string
  subtitleContext: string | null
  deletedAt: string
  expiresAt: string
  deletedByName: string | null
}
