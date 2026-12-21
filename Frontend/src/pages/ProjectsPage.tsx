import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useAuth } from '../context/AuthContext'
import AddTaskForm from '../features/tasks/AddTaskForm'
import StatusManager from '../features/tasks/StatusManager'
import StatusProgressBar from '../features/tasks/StatusProgressBar'
import TaskList from '../features/tasks/TaskList'
import * as statusesApi from '../features/tasks/statusesApi'
import * as tasksApi from '../features/tasks/tasksApi'
import { taskToPayload } from '../features/tasks/taskPayload'
import { canEditTask } from '../features/tasks/taskPermissions'
import type { Status, TaskItem, TaskPayload, UserSummary } from '../features/tasks/types'
import { useTaskOrder } from '../features/tasks/useTaskOrder'
import * as usersApi from '../features/users/usersApi'
import { statusLabel } from '../lib/statusLabel'

export default function ProjectsPage() {
  const { t } = useTranslation()
  const { role, canManageContent, userId } = useAuth()
  const [tasks, setTasks] = useState<TaskItem[]>([])
  const [statuses, setStatuses] = useState<Status[]>([])
  const [users, setUsers] = useState<UserSummary[]>([])
  const [loading, setLoading] = useState(true)
  const [showAddForm, setShowAddForm] = useState(false)
  const [showStatusManager, setShowStatusManager] = useState(false)
  const [draggedTaskId, setDraggedTaskId] = useState<number | null>(null)

  const mainTasks = tasks.filter((t) => !t.isRoutine)
  const boardStatuses = statuses.filter((status) => status.name !== 'Günlük Görevler')
  const { orderedTasks, reorder } = useTaskOrder('taskOrder', userId, mainTasks)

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

  async function handleCreateStatus(name: string) {
    const { data } = await statusesApi.createStatus(name)
    setStatuses((prev) => [...prev, data])
  }

  async function handleRenameStatus(id: number, name: string) {
    const { data } = await statusesApi.updateStatus(id, name)
    setStatuses((prev) => prev.map((status) => (status.id === id ? data : status)))
    setTasks((prev) =>
      prev.map((task) => (task.status.id === id ? { ...task, status: data } : task)),
    )
  }

  async function handleDeleteStatus(id: number) {
    await statusesApi.deleteStatus(id)
    setStatuses((prev) => prev.filter((status) => status.id !== id))
  }

  async function handleSetStatusColor(id: number, color: string | null) {
    const { data } = await statusesApi.setStatusColor(id, color)
    setStatuses((prev) => prev.map((status) => (status.id === id ? data : status)))
    setTasks((prev) =>
      prev.map((task) => (task.status.id === id ? { ...task, status: data } : task)),
    )
  }

  async function handleDropOnStatus(statusId: number) {
    const taskId = draggedTaskId
    setDraggedTaskId(null)
    if (taskId === null) return

    const task = tasks.find((t) => t.id === taskId)
    if (!task || task.status.id === statusId || !canEditTask(task, role, userId)) return

    const { data } = await tasksApi.updateTask(taskId, { ...taskToPayload(task), statusId })
    setTasks((prev) => prev.map((t) => (t.id === taskId ? data : t)))
  }

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-5xl space-y-4">
        <div>
          <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('projects.title')}</h1>
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('projects.subtitle')}</p>
        </div>

        {loading ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
        ) : (
          <>
            {mainTasks.length > 0 && (
              <StatusProgressBar
                segments={boardStatuses.map((status) => ({
                  key: String(status.id),
                  label: statusLabel(status.name),
                  color: status.color ?? '#9ca3af',
                  count: mainTasks.filter((t) => t.status.id === status.id).length,
                }))}
              />
            )}

            {!canManageContent && (
              <p className="text-xs text-gray-400 dark:text-gray-500">{t('projects.noPermission')}</p>
            )}

            {canManageContent &&
              (showStatusManager ? (
                <StatusManager
                  statuses={statuses}
                  onCreate={handleCreateStatus}
                  onRename={handleRenameStatus}
                  onDelete={handleDeleteStatus}
                  onSetColor={handleSetStatusColor}
                  onCancel={() => setShowStatusManager(false)}
                />
              ) : (
                <button
                  type="button"
                  onClick={() => setShowStatusManager(true)}
                  className="rounded-md border border-gray-300 px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                >
                  {t('projects.addStatus')}
                </button>
              ))}

            {canManageContent &&
              (showAddForm ? (
                <AddTaskForm
                  statuses={statuses}
                  users={users}
                  onCreate={handleCreate}
                  onCancel={() => setShowAddForm(false)}
                />
              ) : (
                <button
                  type="button"
                  onClick={() => setShowAddForm(true)}
                  className="rounded-md bg-[var(--accent-600)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--accent-700)]"
                >
                  {t('projects.addProject')}
                </button>
              ))}

            <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
              {statuses
                .filter((status) => status.name !== 'Günlük Görevler')
                .map((status) => {
                  const statusTasks = orderedTasks.filter((t) => t.status.id === status.id)
                  return (
                    <section
                      key={status.id}
                      className="flex flex-col gap-3 rounded-2xl border border-gray-200 bg-gray-50/60 p-3 dark:border-gray-800 dark:bg-gray-900/40"
                      onDragOver={(e) => {
                        if (draggedTaskId !== null) e.preventDefault()
                      }}
                      onDrop={() => handleDropOnStatus(status.id)}
                    >
                      <h2 className="flex items-center gap-2 px-1 text-sm font-semibold text-gray-900 dark:text-gray-100">
                        <span
                          className="h-2.5 w-2.5 shrink-0 rounded-full"
                          style={{ backgroundColor: status.color ?? '#9ca3af' }}
                        />
                        {statusLabel(status.name)}
                        <span className="font-normal text-gray-400 dark:text-gray-500">({statusTasks.length})</span>
                      </h2>
                      {statusTasks.length === 0 ? (
                        <p className="rounded-xl border border-dashed border-gray-300 p-4 text-center text-sm text-gray-400 dark:border-gray-700 dark:text-gray-500">
                          {t('projects.emptyStatus')}
                        </p>
                      ) : (
                        <TaskList
                          tasks={statusTasks}
                          onDelete={handleDelete}
                          onReorder={reorder}
                          onDragStartTask={setDraggedTaskId}
                          onDragEndTask={() => setDraggedTaskId(null)}
                          bubbled
                          bubbleColor={status.color}
                        />
                      )}
                    </section>
                  )
                })}
            </div>
          </>
        )}
      </div>
    </div>
  )
}
