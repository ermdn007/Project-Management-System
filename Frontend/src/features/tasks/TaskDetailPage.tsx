import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { Lock } from 'lucide-react'
import ConfirmDialog from '../../components/ConfirmDialog'
import DateField from '../../components/DateField'
import { useAuth } from '../../context/AuthContext'
import { useDateFormat } from '../../context/DateFormatContext'
import { useTheme } from '../../context/ThemeContext'
import { paletteVivid } from '../../lib/colorAdapt'
import { scrollToTaskSection, type TaskSection } from '../../lib/taskSection'
import { displayName } from '../../lib/userDisplay'
import TaskActivityLog from '../activityLog/TaskActivityLog'
import AddTaskForm from './AddTaskForm'
import EditorAssignSelect from './EditorAssignSelect'
import RoutineWorkLogSection from './RoutineWorkLogSection'
import TaskList from './TaskList'
import TaskNotesSection from './TaskNotesSection'
import * as statusesApi from './statusesApi'
import * as tasksApi from './tasksApi'
import { taskToPayload as toPayload } from './taskPayload'
import { canEditTask, canRenameTableColumns } from './taskPermissions'
import { PRIORITY_LABELS, type EditorRole, type Priority, type Status, type TaskItem, type TaskPayload, type UserSummary } from './types'
import { ROLE_LABELS } from '../../lib/roleLabels'
import { useTaskOrder } from './useTaskOrder'
import * as usersApi from '../users/usersApi'
import CustomTableEditor from '../customtable/CustomTableEditor'
import { TableUndoProvider, UndoButton } from '../customtable/TableUndoContext'
import TaskReportModal from '../taskReports/TaskReportModal'
import * as taskReportsApi from '../taskReports/taskReportsApi'
import type { TaskReportDetail } from '../taskReports/types'
import { dateLocale } from '../../lib/dateLocale'
import { statusLabel } from '../../lib/statusLabel'

export default function TaskDetailPage() {
  const { t } = useTranslation()
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const location = useLocation()
  const scrolledForKey = useRef<string | null>(null)
  const { userId, role, isAdmin, canManageContent } = useAuth()
  const { format: dateFormat, timeFormat } = useDateFormat()
  const { mode } = useTheme()
  const [task, setTask] = useState<TaskItem | null>(null)
  const [statuses, setStatuses] = useState<Status[]>([])
  const [users, setUsers] = useState<UserSummary[]>([])
  const [subtasks, setSubtasks] = useState<TaskItem[]>([])
  const [showAddSubtask, setShowAddSubtask] = useState(false)
  const [isEditing, setIsEditing] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [loading, setLoading] = useState(true)
  const [notFound, setNotFound] = useState(false)
  const [reportModal, setReportModal] = useState<TaskReportDetail | null>(null)
  const [confirmGenerateReport, setConfirmGenerateReport] = useState(false)
  const [resolutionPortalNode, setResolutionPortalNode] = useState<HTMLDivElement | null>(null)

  useEffect(() => {
    async function load() {
      setIsEditing(false)
      setConfirmDelete(false)
      try {
        const [taskRes, statusesRes, usersRes, subtasksRes] = await Promise.all([
          tasksApi.getTask(Number(id)),
          statusesApi.getStatuses(),
          usersApi.getUsers(),
          tasksApi.getSubtasks(Number(id)),
        ])
        setTask(taskRes.data)
        setStatuses(statusesRes.data)
        setUsers(usersRes.data)
        setSubtasks(subtasksRes.data)
      } catch {
        setNotFound(true)
      } finally {
        setLoading(false)
      }
    }
    load()
  }, [id])

  // A notification or activity-log entry can link here with a section hint (table,
  // subtasks, routine work log). Wait for the task to actually render before scrolling,
  // and only once per navigation — later re-renders (e.g. after an edit) must not re-trigger it.
  useEffect(() => {
    if (!task) return
    const section = (location.state as { scrollTo?: TaskSection } | null)?.scrollTo
    if (!section || scrolledForKey.current === location.key) return
    scrolledForKey.current = location.key
    requestAnimationFrame(() => scrollToTaskSection(section))
  }, [task, location.state, location.key])

  const canEdit = task !== null && canEditTask(task, role, userId)
  const canRenameColumns = task !== null && canRenameTableColumns(task, role, userId)
  const canChangeStatus =
    canEdit || (task !== null && task.isRoutine && task.assignees.some((a) => a.id === userId))
  const canAddSubtask = canEdit && canManageContent
  const { orderedTasks: orderedSubtasks, reorder: reorderSubtasks } = useTaskOrder(
    `subtaskOrder:${id}`,
    userId,
    subtasks,
  )

  function formatDate(value: string | null) {
    if (!value) return '—'
    const [y, m, d] = value.split('-')
    return dateFormat === 'DMY' ? `${d}.${m}.${y}` : `${m}.${d}.${y}`
  }

  function formatDateTime(value: string) {
    return new Date(value).toLocaleString(dateLocale(), {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      hour12: timeFormat === '12',
    })
  }

  async function handleUpdate(payload: TaskPayload) {
    if (!task || !(canEdit || canChangeStatus)) return
    const { data } = await tasksApi.updateTask(task.id, payload)
    setTask(data)
  }

  async function handleGenerateReport() {
    if (!task) return
    const { data } = await taskReportsApi.generateTaskReport(task.id)
    setReportModal(data)
  }

  async function handleSetEditors(editorGrants: { userId: number; role: EditorRole }[]) {
    if (!task || !canManageContent) return
    const { data } = await tasksApi.setTaskEditors(task.id, editorGrants)
    setTask(data)
  }

  async function handleDelete() {
    if (!task || !canEdit) return
    await tasksApi.deleteTask(task.id)
    navigate(task.isRoutine ? '/routine' : '/projects')
  }

  async function handleCreateSubtask(payload: TaskPayload) {
    const { data } = await tasksApi.createTask(payload)
    setSubtasks((prev) => [data, ...prev])
    setShowAddSubtask(false)
    return data
  }

  async function handleDeleteSubtask(subId: number) {
    await tasksApi.deleteTask(subId)
    setSubtasks((prev) => prev.filter((s) => s.id !== subId))
  }

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-50 px-4 py-8 text-sm text-gray-500 dark:bg-gray-950 dark:text-gray-400">
        {t('common.loading')}
      </div>
    )
  }

  if (notFound || !task) {
    return (
      <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
        <div className="mx-auto max-w-2xl space-y-4">
          <p className="text-sm text-gray-700 dark:text-gray-300">{t('taskDetail.notFound')}</p>
          <Link to="/projects" className="text-sm font-medium text-gray-900 underline dark:text-gray-100">
            {t('taskDetail.backToList')}
          </Link>
        </div>
      </div>
    )
  }

  const canToggleEdit = canEdit || canChangeStatus

  return (
    <TableUndoProvider>
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-4">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-4">
            <Link
              to={task.isRoutine ? '/routine' : '/projects'}
              className="text-sm font-medium text-gray-900 underline dark:text-gray-100"
            >
              {t('taskDetail.backToList')}
            </Link>
            {task.parentTaskId && (
              <Link
                to={`/tasks/${task.parentTaskId}`}
                className="text-sm font-medium text-gray-900 underline dark:text-gray-100"
              >
                {t('taskDetail.backToParent')}
              </Link>
            )}
          </div>
          <div className="flex items-center gap-3">
            {!task.isRoutine && <UndoButton />}
            <TaskActivityLog taskId={task.id} />
            <button
              type="button"
              onClick={() => setConfirmGenerateReport(true)}
              className="rounded-md border border-gray-300 px-3 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
            >
              {t('taskDetail.generateReport')}
            </button>
            <button
              type="button"
              onClick={() => setConfirmDelete(true)}
              disabled={!canEdit}
              className="text-sm text-red-600 hover:underline disabled:cursor-not-allowed disabled:text-gray-300 disabled:hover:no-underline dark:text-red-400 dark:disabled:text-gray-600"
            >
              {t('taskDetail.deleteTask')}
            </button>
          </div>
        </div>

        {reportModal && <TaskReportModal report={reportModal} onClose={() => setReportModal(null)} />}

        {confirmGenerateReport && (
          <ConfirmDialog
            title={t('taskDetail.reportConfirmTitle')}
            message={t('taskDetail.reportConfirmMessage')}
            confirmLabel={t('taskDetail.reportConfirmLabel')}
            onCancel={() => setConfirmGenerateReport(false)}
            onConfirm={() => {
              setConfirmGenerateReport(false)
              handleGenerateReport()
            }}
          />
        )}

        {confirmDelete && (
          <ConfirmDialog
            title={t('taskDetail.deleteConfirmTitle')}
            message={t('taskDetail.deleteConfirmMessage', { title: task.title })}
            onCancel={() => setConfirmDelete(false)}
            onConfirm={() => {
              setConfirmDelete(false)
              handleDelete()
            }}
          />
        )}

        <div className="space-y-4 rounded-xl border border-gray-200 bg-white p-6 shadow-sm dark:border-gray-800 dark:bg-gray-900">
          <div className="flex items-start justify-between gap-4">
            {isEditing && canEdit ? (
              <input
                key={task.id}
                defaultValue={task.title}
                autoFocus
                onBlur={(e) => {
                  const value = e.target.value.trim()
                  if (value && value !== task.title) {
                    handleUpdate({ ...toPayload(task), title: value })
                  } else {
                    e.target.value = task.title
                  }
                }}
                className="min-w-0 flex-1 rounded-md border border-gray-300 px-3 py-1.5 text-lg font-semibold text-gray-900 focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
              />
            ) : (
              <h2 className="flex items-center gap-2 text-lg font-semibold text-gray-900 dark:text-gray-100">
                {task.title}
                {task.isPrivate && (
                  <span
                    title={t('taskDetail.privateTitle')}
                    className="inline-flex shrink-0 items-center gap-1 rounded-full bg-gray-100 px-2 py-0.5 text-[11px] font-medium text-gray-500 dark:bg-gray-800 dark:text-gray-400"
                  >
                    <Lock size={11} strokeWidth={2} />
                    {t('taskDetail.privateBadge')}
                  </span>
                )}
              </h2>
            )}
            {canToggleEdit && (
              <button
                type="button"
                onClick={() => setIsEditing((prev) => !prev)}
                className="shrink-0 rounded-md border border-gray-300 px-3 py-1.5 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
              >
                {isEditing ? t('common.close') : t('common.edit')}
              </button>
            )}
          </div>

          {!isEditing ? (
            <div className="space-y-4 text-sm">
              <div className="grid grid-cols-4 gap-2">
                <div className="rounded-lg bg-gray-50 p-2.5 dark:bg-gray-800/60">
                  <div className="text-[11px] font-medium text-gray-500 dark:text-gray-400">{t('taskDetail.status')}</div>
                  <div className="mt-1 flex items-center gap-1.5 text-xs font-semibold text-gray-900 dark:text-gray-100">
                    {task.isRoutine && task.isResolved ? (
                      <>
                        <span className="h-1.5 w-1.5 shrink-0 rounded-full bg-emerald-500" />
                        {t('taskDetail.resolved')}
                      </>
                    ) : (
                      <>
                        {task.status.color && (
                          <span
                            className="h-1.5 w-1.5 shrink-0 rounded-full"
                            style={{ backgroundColor: paletteVivid(task.status.color, mode === 'dark') }}
                          />
                        )}
                        {statusLabel(task.status.name)}
                      </>
                    )}
                  </div>
                </div>
                <div className="rounded-lg bg-gray-50 p-2.5 dark:bg-gray-800/60">
                  <div className="text-[11px] font-medium text-gray-500 dark:text-gray-400">{t('taskDetail.priority')}</div>
                  <div className="mt-1 text-xs font-semibold text-gray-900 dark:text-gray-100">{PRIORITY_LABELS[task.priority]}</div>
                </div>
                <div className="rounded-lg bg-gray-50 p-2.5 dark:bg-gray-800/60">
                  <div className="text-[11px] font-medium text-gray-500 dark:text-gray-400">{t('taskDetail.start')}</div>
                  <div className="mt-1 text-xs font-semibold text-gray-900 dark:text-gray-100">
                    {task.isRoutine ? formatDateTime(task.createdAt) : formatDate(task.startDate)}
                  </div>
                </div>
                <div className="rounded-lg bg-gray-50 p-2.5 dark:bg-gray-800/60">
                  <div className="text-[11px] font-medium text-gray-500 dark:text-gray-400">{t('taskDetail.end')}</div>
                  <div className="mt-1 text-xs font-semibold text-gray-900 dark:text-gray-100">{formatDate(task.endDate)}</div>
                </div>
              </div>

              <div className="divide-y divide-gray-100 dark:divide-gray-800">
                {task.isRoutine && (
                  <>
                    <div className="flex items-center justify-between gap-4 py-2">
                      <span className="text-gray-500 dark:text-gray-400">{t('taskDetail.requestedBy')}</span>
                      <span className="text-gray-900 dark:text-gray-100">{task.requester ? displayName(task.requester) : '—'}</span>
                    </div>
                    <div className="flex items-start justify-between gap-4 py-2">
                      <span className="shrink-0 text-gray-500 dark:text-gray-400">{t('taskDetail.description')}</span>
                      <span className="whitespace-pre-wrap text-right text-gray-900 dark:text-gray-100">{task.description || '—'}</span>
                    </div>
                    <div className="flex items-start justify-between gap-4 py-2">
                      <span className="shrink-0 text-gray-500 dark:text-gray-400">{t('taskDetail.task')}</span>
                      <span className="whitespace-pre-wrap text-right text-gray-900 dark:text-gray-100">{task.dutyDescription || '—'}</span>
                    </div>
                  </>
                )}
                <div className="flex items-start justify-between gap-4 py-2">
                  <span className="shrink-0 text-gray-500 dark:text-gray-400">{t('taskDetail.authorizedUsers')}</span>
                  <span className="text-right text-gray-900 dark:text-gray-100">
                    {task.editorGrants.length > 0
                      ? task.editorGrants.map((g) => `${displayName(g.user)} (${ROLE_LABELS[g.role]})`).join(', ')
                      : t('taskDetail.noAuthorizedUsers')}
                  </span>
                </div>
              </div>
            </div>
          ) : (
            <div className="space-y-4">
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('taskDetail.status')}</label>
                  <select
                    value={task.status.id}
                    disabled={!canChangeStatus}
                    onChange={(e) => handleUpdate({ ...toPayload(task), statusId: Number(e.target.value) })}
                    className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm disabled:cursor-not-allowed disabled:bg-gray-100 disabled:text-gray-400 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100 dark:disabled:bg-gray-900 dark:disabled:text-gray-600"
                  >
                    {statuses.map((status) => (
                      <option key={status.id} value={status.id}>
                        {statusLabel(status.name)}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="space-y-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('taskDetail.priority')}</label>
                  <select
                    value={task.priority}
                    disabled={!canEdit}
                    onChange={(e) => handleUpdate({ ...toPayload(task), priority: e.target.value as Priority })}
                    className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm disabled:cursor-not-allowed disabled:bg-gray-100 disabled:text-gray-400 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100 dark:disabled:bg-gray-900 dark:disabled:text-gray-600"
                  >
                    {Object.entries(PRIORITY_LABELS).map(([value, label]) => (
                      <option key={value} value={value}>
                        {label}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="space-y-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('taskDetail.startDate')}</label>
                  {task.isRoutine ? (
                    <div className="rounded-md border border-gray-300 bg-gray-100 px-3 py-2 text-sm text-gray-500 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-400">
                      {formatDateTime(task.createdAt)}
                    </div>
                  ) : (
                    <DateField
                      value={task.startDate}
                      disabled={!canEdit}
                      onChange={(value) => handleUpdate({ ...toPayload(task), startDate: value })}
                    />
                  )}
                </div>

                <div className="space-y-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('taskDetail.endDate')}</label>
                  <DateField
                    value={task.endDate}
                    disabled={!canEdit}
                    onChange={(value) => handleUpdate({ ...toPayload(task), endDate: value })}
                  />
                </div>
              </div>

              {task.isRoutine && (
                <>
                  <div className="space-y-1">
                    <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('taskDetail.requestedBy')}</label>
                    <select
                      value={task.requester?.id ?? ''}
                      disabled={!canEdit}
                      onChange={(e) =>
                        handleUpdate({
                          ...toPayload(task),
                          requesterUserId: e.target.value === '' ? null : Number(e.target.value),
                        })
                      }
                      className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm disabled:cursor-not-allowed disabled:bg-gray-100 disabled:text-gray-400 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100 dark:disabled:bg-gray-900 dark:disabled:text-gray-600"
                    >
                      <option value="">{t('taskDetail.notSelected')}</option>
                      {users.map((user) => (
                        <option key={user.id} value={user.id}>
                          {displayName(user)}
                        </option>
                      ))}
                    </select>
                  </div>

                  <div className="space-y-1">
                    <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('taskDetail.description')}</label>
                    <textarea
                      key={`${task.id}-description`}
                      defaultValue={task.description ?? ''}
                      readOnly={!canEdit}
                      rows={2}
                      onBlur={(e) => {
                        if (!canEdit) return
                        const value = e.target.value.trim() || null
                        if (value !== task.description) {
                          handleUpdate({ ...toPayload(task), description: value })
                        }
                      }}
                      className="w-full rounded-md border border-gray-300 px-3 py-2 text-sm focus:border-gray-500 focus:outline-none read-only:cursor-not-allowed read-only:bg-gray-100 read-only:text-gray-500 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100 dark:read-only:bg-gray-900 dark:read-only:text-gray-500"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('taskDetail.task')}</label>
                    <textarea
                      key={`${task.id}-duty`}
                      defaultValue={task.dutyDescription ?? ''}
                      readOnly={!canEdit}
                      rows={2}
                      onBlur={(e) => {
                        if (!canEdit) return
                        const value = e.target.value.trim() || null
                        if (value !== task.dutyDescription) {
                          handleUpdate({ ...toPayload(task), dutyDescription: value })
                        }
                      }}
                      className="w-full rounded-md border border-gray-300 px-3 py-2 text-sm focus:border-gray-500 focus:outline-none read-only:cursor-not-allowed read-only:bg-gray-100 read-only:text-gray-500 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100 dark:read-only:bg-gray-900 dark:read-only:text-gray-500"
                    />
                  </div>
                </>
              )}

              {canManageContent && (
                <div className="space-y-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('taskDetail.authorizedUsers')}</label>
                  <p className="text-xs text-gray-400 dark:text-gray-500">
                    {t('taskDetail.authorizeHint')}
                  </p>
                  <EditorAssignSelect
                    users={users}
                    grants={task.editorGrants.map((g) => ({ userId: g.user.id, role: g.role }))}
                    onChange={handleSetEditors}
                  />
                </div>
              )}
            </div>
          )}

          <TaskNotesSection taskId={task.id} userId={userId} taskResolved={task.isResolved} isAdmin={isAdmin} />

          {task.isRoutine && <div ref={setResolutionPortalNode} />}
        </div>

        {!task.isRoutine && (
          <div className="space-y-2" id="subtasks-section">
            <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">{t('taskDetail.subprojects')}</h2>
            {statuses.map((status) => {
              const statusTasks = orderedSubtasks.filter((t) => t.status.id === status.id)
              if (statusTasks.length === 0) return null
              return (
                <section key={status.id} className="space-y-1">
                  <h3 className="text-xs font-medium text-gray-500 dark:text-gray-400">
                    {statusLabel(status.name)} ({statusTasks.length})
                  </h3>
                  <TaskList
                    tasks={statusTasks}
                    onDelete={handleDeleteSubtask}
                    onReorder={reorderSubtasks}
                    bubbled
                    bubbleColor={status.color}
                  />
                </section>
              )
            })}
            {subtasks.length === 0 && <p className="text-sm text-gray-400 dark:text-gray-500">{t('taskDetail.noSubprojects')}</p>}
            {canAddSubtask &&
              (showAddSubtask ? (
                <AddTaskForm
                  statuses={statuses}
                  users={users}
                  onCreate={handleCreateSubtask}
                  onCancel={() => setShowAddSubtask(false)}
                  parentTaskId={task.id}
                />
              ) : (
                <button
                  type="button"
                  onClick={() => setShowAddSubtask(true)}
                  className="rounded-md border border-gray-300 px-3 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                >
                  {t('taskDetail.addSubproject')}
                </button>
              ))}
          </div>
        )}

        {task.isRoutine && (
          <div id="routine-section">
          <RoutineWorkLogSection
            taskId={task.id}
            task={task}
            canEdit={canEdit}
            userId={userId}
            isAdmin={isAdmin}
            users={users}
            onAssigneesAdded={(added) => {
              setTask((prev) => {
                if (!prev) return prev
                const existingIds = new Set(prev.assignees.map((a) => a.id))
                const newOnes = added.filter((a) => !existingIds.has(a.id))
                return newOnes.length > 0 ? { ...prev, assignees: [...prev.assignees, ...newOnes] } : prev
              })
            }}
            onTaskResolved={(updated) => setTask(updated)}
            resolutionPortalNode={resolutionPortalNode}
          />
          </div>
        )}
      </div>

      {!task.isRoutine && (
        <div className="mt-4 w-full" id="custom-table-section">
          <CustomTableEditor taskId={task.id} canEdit={canEdit} canRenameColumns={canRenameColumns} />
        </div>
      )}
    </div>
    </TableUndoProvider>
  )
}
