import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import DateField from '../../components/DateField'
import { useAuth } from '../../context/AuthContext'
import * as taskNotesApi from './taskNotesApi'
import EditorAssignSelect from './EditorAssignSelect'
import { PRIORITY_LABELS, type EditorRole, type Priority, type Status, type TaskItem, type TaskPayload, type UserSummary } from './types'
import { statusLabel } from '../../lib/statusLabel'

interface Props {
  statuses: Status[]
  users: UserSummary[]
  onCreate: (payload: TaskPayload) => Promise<TaskItem>
  onCancel?: () => void
  hideStatusAndPriority?: boolean
  fixedStatusId?: number
  parentTaskId?: number
}

export default function AddTaskForm({
  statuses,
  users,
  onCreate,
  onCancel,
  hideStatusAndPriority,
  fixedStatusId,
  parentTaskId,
}: Props) {
  const { t } = useTranslation()
  const { isAdmin } = useAuth()
  const [title, setTitle] = useState('')
  const [statusId, setStatusId] = useState<number | ''>('')
  const [priority, setPriority] = useState<Priority>('Orta')
  const [startDate, setStartDate] = useState<string | null>(null)
  const [endDate, setEndDate] = useState<string | null>(null)
  const [editorGrants, setEditorGrants] = useState<{ userId: number; role: EditorRole }[]>([])
  const [description, setDescription] = useState('')
  const [dutyDescription, setDutyDescription] = useState('')
  const [files, setFiles] = useState<FileList | null>(null)
  const [isPrivate, setIsPrivate] = useState(false)
  const [submitting, setSubmitting] = useState(false)

  const effectiveStatusId = hideStatusAndPriority
    ? fixedStatusId
    : statusId === ''
      ? statuses[0]?.id
      : statusId

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (!title.trim() || !effectiveStatusId) {
      return
    }

    setSubmitting(true)
    try {
      const created = await onCreate({
        title: title.trim(),
        statusId: effectiveStatusId,
        priority,
        startDate,
        endDate,
        assigneeUserIds: [],
        editorGrants,
        ...(parentTaskId !== undefined ? { parentTaskId } : {}),
        isRoutine: hideStatusAndPriority,
        ...(isAdmin ? { isPrivate } : {}),
        ...(hideStatusAndPriority
          ? { description: description.trim() || null, dutyDescription: dutyDescription.trim() || null }
          : {}),
      })

      if (files && files.length > 0) {
        const { data: note } = await taskNotesApi.createNote(created.id, 'Dosya eki')
        await taskNotesApi.uploadAttachments(created.id, note.id, files)
      }

      setTitle('')
      setPriority('Orta')
      setStartDate(null)
      setEndDate(null)
      setEditorGrants([])
      setDescription('')
      setDutyDescription('')
      setFiles(null)
      setIsPrivate(false)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="relative flex flex-wrap items-end gap-3 rounded-xl border border-gray-200 bg-white p-4 pr-10 shadow-sm dark:border-gray-800 dark:bg-gray-900"
    >
      {onCancel && (
        <button
          type="button"
          onClick={onCancel}
          title={t('addTask.cancel')}
          className="absolute right-2 top-2 rounded px-1.5 py-0.5 text-sm text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:text-gray-500 dark:hover:bg-gray-800 dark:hover:text-gray-300"
        >
          ✕
        </button>
      )}

      <div className="flex min-w-48 flex-1 flex-col gap-1">
        <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('addTask.titleLabel')}</label>
        <input
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          required
          placeholder={t('addTask.titlePlaceholder')}
          className="rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
        />
      </div>

      {!hideStatusAndPriority && (
        <>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('addTask.status')}</label>
            <select
              value={effectiveStatusId ?? ''}
              onChange={(e) => setStatusId(Number(e.target.value))}
              className="rounded-md border border-gray-300 px-2 py-1.5 text-sm dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            >
              {statuses.map((status) => (
                <option key={status.id} value={status.id}>
                  {statusLabel(status.name)}
                </option>
              ))}
            </select>
          </div>

          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('addTask.priority')}</label>
            <select
              value={priority}
              onChange={(e) => setPriority(e.target.value as Priority)}
              className="rounded-md border border-gray-300 px-2 py-1.5 text-sm dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            >
              {Object.entries(PRIORITY_LABELS).map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
            </select>
          </div>
        </>
      )}

      {!hideStatusAndPriority && (
        <div className="flex flex-col gap-1">
          <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('addTask.start')}</label>
          <DateField value={startDate} onChange={setStartDate} />
        </div>
      )}

      <div className="flex flex-col gap-1">
        <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('addTask.end')}</label>
        <DateField value={endDate} onChange={setEndDate} />
      </div>

      <div className="flex w-40 flex-col gap-1">
        <label className="text-xs font-medium text-gray-600 dark:text-gray-400" title={t('addTask.authorizeHint')}>
          {t('addTask.authorizeLabel')}
        </label>
        <EditorAssignSelect users={users} grants={editorGrants} onChange={setEditorGrants} />
      </div>

      {hideStatusAndPriority && (
        <>
          <div className="flex w-full min-w-48 flex-col gap-1">
            <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('addTask.description')}</label>
            <textarea
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              rows={2}
              className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            />
          </div>

          <div className="flex w-full min-w-48 flex-col gap-1">
            <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('addTask.task')}</label>
            <textarea
              value={dutyDescription}
              onChange={(e) => setDutyDescription(e.target.value)}
              rows={2}
              className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            />
          </div>
        </>
      )}

      <div className="flex flex-col gap-1">
        <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('addTask.fileOptional')}</label>
        <input
          type="file"
          multiple
          onChange={(e) => setFiles(e.target.files)}
          className="text-xs text-gray-600 file:mr-2 file:rounded-md file:border file:border-gray-300 file:bg-white file:px-2 file:py-1 file:text-xs file:font-medium file:text-gray-700 hover:file:bg-gray-100 dark:text-gray-400 dark:file:border-gray-700 dark:file:bg-gray-800 dark:file:text-gray-300"
        />
      </div>

      {isAdmin && (
        <label
          className="flex items-center gap-1.5 text-xs font-medium text-gray-600 dark:text-gray-400"
          title={t('addTask.privateHint')}
        >
          <input type="checkbox" checked={isPrivate} onChange={(e) => setIsPrivate(e.target.checked)} />
          {t('addTask.privateLabel')}
        </label>
      )}

      <button
        type="submit"
        disabled={submitting}
        className="rounded-md bg-[var(--accent-600)] px-4 py-1.5 text-sm font-medium text-white hover:bg-[var(--accent-700)] disabled:opacity-50"
      >
        {t('common.add')}
      </button>
    </form>
  )
}
