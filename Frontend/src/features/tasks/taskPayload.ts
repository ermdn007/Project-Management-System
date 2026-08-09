import type { TaskItem, TaskPayload } from './types'

export function taskToPayload(task: TaskItem): TaskPayload {
  return {
    title: task.title,
    statusId: task.status.id,
    priority: task.priority,
    startDate: task.startDate,
    endDate: task.endDate,
    assigneeUserIds: task.assignees.map((a) => a.id),
    requesterUserId: task.requester?.id ?? null,
    description: task.description,
    dutyDescription: task.dutyDescription,
  }
}
