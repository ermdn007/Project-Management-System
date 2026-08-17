import { api } from '../../lib/api'
import type { ActivityLogPage } from './types'

export interface GetActivityLogParams {
  userId?: number | null
  taskId?: number | null
  from?: string | null
  to?: string | null
  search?: string | null
  skip?: number
  take?: number
}

export function getActivityLog(params: GetActivityLogParams) {
  return api.get<ActivityLogPage>('/api/activity-log', {
    params: {
      userId: params.userId ?? undefined,
      taskId: params.taskId ?? undefined,
      from: params.from ?? undefined,
      to: params.to ?? undefined,
      search: params.search || undefined,
      skip: params.skip ?? 0,
      take: params.take ?? 50,
    },
  })
}
