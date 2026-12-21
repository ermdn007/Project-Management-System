import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { CheckCircle2 } from 'lucide-react'
import { useAuth } from '../context/AuthContext'
import AddTaskForm from '../features/tasks/AddTaskForm'
import StatusProgressBar from '../features/tasks/StatusProgressBar'
import TaskList from '../features/tasks/TaskList'
import * as statusesApi from '../features/tasks/statusesApi'
import * as tasksApi from '../features/tasks/tasksApi'
import { displayName } from '../lib/userDisplay'
import type { Status, TaskItem, TaskPayload, UserSummary } from '../features/tasks/types'
import { useTaskOrder } from '../features/tasks/useTaskOrder'
import * as usersApi from '../features/users/usersApi'
import { dateLocale } from '../lib/dateLocale'
import { statusLabel } from '../lib/statusLabel'

export default function RoutinePage() {
  const { t } = useTranslation()
  const { canManageContent, userId } = useAuth()
  const [tasks, setTasks] = useState<TaskItem[]>([])
  const [statuses, setStatuses] = useState<Status[]>([])
  const [users, setUsers] = useState<UserSummary[]>([])
  const [loading, setLoading] = useState(true)
  const [showAddForm, setShowAddForm] = useState(false)

  const dailyStatus = statuses.find((s) => s.name === 'Günlük Görevler')
  const routineTasks = tasks.filter((t) => t.isRoutine)
  const { orderedTasks, reorder } = useTaskOrder('routineOrder', userId, routineTasks)
  const unresolvedTasks = orderedTasks.filter((t) => !t.isResolved)
  const resolvedTasks = routineTasks
    .filter((t) => t.isResolved)
    .slice()
    .sort((a, b) => new Date(b.resolvedAt ?? 0).getTime() - new Date(a.resolvedAt ?? 0).getTime())

  async function loadAll() {
    const [tasksRes, statusesRes, usersRes] = await Promise.all([
      tasksApi.getTasks(),
      statusesApi.getStatuses(),
      usersApi.getUsers(),
    ])
    setTasks(tasksRes.data)
    setStatuses(statusesRes.data)
    setUsers(usersRes.data)
  }

  useEffect(() => {
    loadAll().finally(() => setLoading(false))
  }, [])

  async function handleCreate(payload: TaskPayload) {
    const { data } = await tasksApi.createTask(payload)
    setTasks((prev) => [data, ...prev])
    setShowAddForm(false)
    return data
  }

  async function handleDelete(id: number) {
    await tasksApi.deleteTask(id)
    setTasks((prev) => prev.filter((task) => task.id !== id))
  }

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-5xl space-y-4">
        <div>
          <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('routinePage.title')}</h1>
          <p className="text-sm text-gray-500 dark:text-gray-400">
            {t('routinePage.description')}
          </p>
        </div>

        {loading ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
        ) : (
          <>
            {routineTasks.length > 0 && (
              <StatusProgressBar
                segments={[
                  ...statuses
                    .filter(
                      (status) =>
                        status.name !== 'Günlük Görevler' &&
                        status.name !== 'Bitti' &&
                        status.name !== 'Devam Ediyor',
                    )
                    .map((status) => ({
                      key: String(status.id),
                      label: statusLabel(status.name),
                      color: status.color ?? '#9ca3af',
                      count: unresolvedTasks.filter((t) => t.status.id === status.id).length,
                    })),
                  { key: 'resolved', label: t('routinePage.resolved'), color: '#10b981', count: resolvedTasks.length },
                ]}
              />
            )}

            {!canManageContent && (
              <p className="text-xs text-gray-400 dark:text-gray-500">{t('routinePage.noPermission')}</p>
            )}

            {canManageContent &&
              (showAddForm ? (
                <AddTaskForm
                  statuses={statuses}
                  users={users}
                  onCreate={handleCreate}
                  onCancel={() => setShowAddForm(false)}
                  hideStatusAndPriority
                  fixedStatusId={dailyStatus?.id ?? statuses[0]?.id}
                />
              ) : (
                <button
                  type="button"
                  onClick={() => setShowAddForm(true)}
                  className="rounded-md bg-[var(--accent-600)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--accent-700)]"
                >
                  {t('routinePage.addTask')}
                </button>
              ))}

            {statuses.map((status) => {
              const statusTasks = unresolvedTasks.filter((t) => t.status.id === status.id)
              if (statusTasks.length === 0) return null
              return (
                <section key={status.id} className="space-y-2">
                  <h2 className="text-lg font-semibold text-gray-900 dark:text-gray-100">
                    {statusLabel(status.name)}{' '}
                    <span className="text-sm font-normal text-gray-400 dark:text-gray-500">
                      ({statusTasks.length})
                    </span>
                  </h2>
                  <TaskList
                    tasks={statusTasks}
                    onDelete={handleDelete}
                    onReorder={reorder}
                    bubbled
                    bubbleColor={status.color}
                    variant="dense"
                  />
                </section>
              )
            })}

            {resolvedTasks.length > 0 && (
              <section className="space-y-2">
                <h2 className="text-lg font-semibold text-gray-900 dark:text-gray-100">
                  {t('routinePage.resolved')}{' '}
                  <span className="text-sm font-normal text-gray-400 dark:text-gray-500">
                    ({resolvedTasks.length})
                  </span>
                </h2>
                <div className="overflow-hidden rounded-xl border border-gray-200 bg-white dark:border-gray-800 dark:bg-gray-900">
                  {resolvedTasks.map((task, i) => (
                    <div
                      key={task.id}
                      className={`flex items-center gap-3 px-3 py-2.5 hover:bg-gray-50 dark:hover:bg-gray-800/60 ${i !== 0 ? 'border-t border-gray-100 dark:border-gray-800' : ''}`}
                    >
                      <CheckCircle2 size={16} strokeWidth={2} className="shrink-0 text-emerald-500" />
                      <Link
                        to={`/tasks/${task.id}`}
                        className="min-w-0 flex-1 truncate text-sm font-medium text-gray-500 hover:underline dark:text-gray-500"
                      >
                        {task.title}
                      </Link>
                      <span className="hidden shrink-0 text-xs text-gray-400 dark:text-gray-500 sm:inline">
                        {task.resolvedBy ? displayName(task.resolvedBy) : '—'}
                        {task.resolvedAt ? ` · ${new Date(task.resolvedAt).toLocaleDateString(dateLocale())}` : ''}
                      </span>
                      <Link
                        to={`/tasks/${task.id}`}
                        className="shrink-0 rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                      >
                        {t('routinePage.details')}
                      </Link>
                      <button
                        type="button"
                        onClick={() => handleDelete(task.id)}
                        title={t('common.delete')}
                        className="flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-red-600 hover:bg-red-50 dark:text-red-400 dark:hover:bg-red-950/40"
                      >
                        ×
                      </button>
                    </div>
                  ))}
                </div>
              </section>
            )}

            {routineTasks.length === 0 && (
              <p className="text-sm text-gray-400 dark:text-gray-500">{t('routinePage.empty')}</p>
            )}
          </>
        )}
      </div>
    </div>
  )
}
