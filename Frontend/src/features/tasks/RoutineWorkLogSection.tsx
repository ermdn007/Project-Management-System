import { ATTACHMENT_ACCEPT, validateAttachmentFiles } from '../../lib/attachmentFiles'
import { useEffect, useState, type FormEvent } from 'react'
import { createPortal } from 'react-dom'
import { useTranslation } from 'react-i18next'
import ConfirmDialog from '../../components/ConfirmDialog'
import { useDateFormat } from '../../context/DateFormatContext'
import { displayName } from '../../lib/userDisplay'
import AssigneeMultiSelect from './AssigneeMultiSelect'
import NoteAttachments from './NoteAttachments'
import * as routineWorkLogApi from './routineWorkLogApi'
import * as tasksApi from './tasksApi'
import type { ResolutionEntry, RoutineWorkLog, TaskItem, TaskNote, UserSummary } from './types'
import { dateLocale } from '../../lib/dateLocale'

interface Props {
  taskId: number
  task: TaskItem
  canEdit: boolean
  userId: number | null
  isAdmin: boolean
  users: UserSummary[]
  onAssigneesAdded?: (added: UserSummary[]) => void
  onTaskResolved: (updated: TaskItem) => void
  /** Container in the task detail card for the task-level resolution bubble — the
   *  "Sonuçlandı" notice, resolution list, self-approve and force-resolve controls all
   *  render there together via portal instead of inline in this section. */
  resolutionPortalNode: HTMLDivElement | null
}

function ResolutionList({ resolutions }: { resolutions: ResolutionEntry[] }) {
  const { t } = useTranslation()
  const { timeFormat } = useDateFormat()

  if (resolutions.length === 0) return null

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

  // Approved names surface first so it's immediately clear who's still pending.
  const sorted = [...resolutions].sort((a, b) => Number(b.isResolved) - Number(a.isResolved))

  return (
    <ul className="space-y-1.5">
      {sorted.map((r) => (
        <li key={r.userId} className="flex items-start gap-2 text-xs">
          <span
            className={`mt-1 h-1.5 w-1.5 shrink-0 rounded-full ${r.isResolved ? 'bg-emerald-500' : 'bg-amber-500'}`}
          />
          <div className="min-w-0 flex-1 space-y-0.5">
            <span className={r.isResolved ? 'text-gray-700 dark:text-gray-300' : 'font-medium text-amber-700 dark:text-amber-400'}>
              {r.userName}
              {r.isResolved
                ? ` — ${t('routineLog.resolution.approved')}${r.resolvedAt ? ` · ${formatDateTime(r.resolvedAt)}` : ''}`
                : ` — ${t('routineLog.resolution.pending')}`}
            </span>
            {r.isResolved && r.report && (
              <p className="whitespace-pre-wrap rounded-md bg-gray-50 px-2 py-1 text-gray-700 dark:bg-gray-800 dark:text-gray-300">
                {r.report}
              </p>
            )}
          </div>
        </li>
      ))}
    </ul>
  )
}

function MyResolutionControl({
  myEntry,
  reportRequired,
  onConfirm,
  onReopen,
}: {
  myEntry: ResolutionEntry | undefined
  reportRequired: boolean
  onConfirm: (report: string) => Promise<void>
  onReopen: () => Promise<void>
}) {
  const { t } = useTranslation()
  const [editing, setEditing] = useState(false)
  const [draft, setDraft] = useState('')
  const [submitting, setSubmitting] = useState(false)

  if (myEntry?.isResolved) {
    return (
      <button
        type="button"
        onClick={onReopen}
        className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
      >
        {t('routineLog.myResolution.revoke')}
      </button>
    )
  }

  if (!editing) {
    return (
      <button
        type="button"
        onClick={() => setEditing(true)}
        className="rounded-md bg-[var(--accent-600)] px-3 py-1 text-xs font-medium text-white hover:bg-[var(--accent-700)]"
      >
        {t('routineLog.myResolution.confirm')}
      </button>
    )
  }

  return (
    <div className="flex flex-1 flex-wrap items-start gap-2">
      <textarea
        value={draft}
        onChange={(e) => setDraft(e.target.value)}
        autoFocus
        rows={2}
        placeholder={reportRequired ? t('routineLog.myResolution.reportRequired') : t('routineLog.myResolution.reportOptional')}
        className="min-w-48 flex-1 rounded-md border border-gray-300 px-2 py-1 text-xs focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
      />
      <div className="flex shrink-0 gap-2">
        <button
          type="button"
          disabled={(reportRequired && !draft.trim()) || submitting}
          onClick={async () => {
            setSubmitting(true)
            try {
              await onConfirm(draft.trim())
              setEditing(false)
              setDraft('')
            } finally {
              setSubmitting(false)
            }
          }}
          className="rounded-md bg-[var(--accent-600)] px-3 py-1 text-xs font-medium text-white hover:bg-[var(--accent-700)] disabled:opacity-50"
        >
          {t('common.confirm')}
        </button>
        <button
          type="button"
          onClick={() => {
            setEditing(false)
            setDraft('')
          }}
          className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
        >
          {t('routineLog.cancel')}
        </button>
      </div>
    </div>
  )
}

function ForceResolutionControl({
  isResolved,
  onForceResolve,
  onForceReopen,
}: {
  isResolved: boolean
  onForceResolve: (report: string | null) => Promise<void>
  onForceReopen: () => Promise<void>
}) {
  const { t } = useTranslation()
  const [editing, setEditing] = useState(false)
  const [draft, setDraft] = useState('')
  const [submitting, setSubmitting] = useState(false)

  if (isResolved) {
    return (
      <button
        type="button"
        onClick={onForceReopen}
        className="rounded-md border border-red-300 px-3 py-1 text-xs font-medium text-red-700 hover:bg-red-50 dark:border-red-900 dark:text-red-400 dark:hover:bg-red-950/40"
      >
        {t('routineLog.force.reopen')}
      </button>
    )
  }

  if (!editing) {
    return (
      <button
        type="button"
        onClick={() => setEditing(true)}
        className="rounded-md border border-red-300 px-3 py-1 text-xs font-medium text-red-700 hover:bg-red-50 dark:border-red-900 dark:text-red-400 dark:hover:bg-red-950/40"
      >
        {t('routineLog.force.resolve')}
      </button>
    )
  }

  return (
    <div className="flex flex-1 flex-wrap items-start gap-2">
      <input
        value={draft}
        onChange={(e) => setDraft(e.target.value)}
        autoFocus
        placeholder={t('routineLog.force.noteOptional')}
        className="min-w-48 flex-1 rounded-md border border-red-300 px-2 py-1 text-xs focus:border-red-500 focus:outline-none dark:border-red-900 dark:bg-gray-800 dark:text-gray-100"
      />
      <div className="flex shrink-0 gap-2">
        <button
          type="button"
          disabled={submitting}
          onClick={async () => {
            setSubmitting(true)
            try {
              await onForceResolve(draft.trim() || null)
              setEditing(false)
              setDraft('')
            } finally {
              setSubmitting(false)
            }
          }}
          className="rounded-md bg-red-600 px-3 py-1 text-xs font-medium text-white hover:bg-red-700 disabled:opacity-50"
        >
          {t('routineLog.force.resolve')}
        </button>
        <button
          type="button"
          onClick={() => {
            setEditing(false)
            setDraft('')
          }}
          className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
        >
          {t('routineLog.cancel')}
        </button>
      </div>
    </div>
  )
}

function LogNotes({
  taskId,
  logId,
  notes,
  userId,
  logResolved,
  isAdmin,
  onChange,
}: {
  taskId: number
  logId: number
  notes: TaskNote[]
  userId: number | null
  logResolved: boolean
  isAdmin: boolean
  onChange: (notes: TaskNote[]) => void
}) {
  const { t } = useTranslation()
  const { timeFormat } = useDateFormat()
  const [showAddForm, setShowAddForm] = useState(false)
  const [newContent, setNewContent] = useState('')
  const [newFiles, setNewFiles] = useState<FileList | null>(null)
  const [fileError, setFileError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [editDraft, setEditDraft] = useState('')
  const [deleteTargetId, setDeleteTargetId] = useState<number | null>(null)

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

  async function handleCreate(event: FormEvent) {
    event.preventDefault()
    if (!newContent.trim()) return
    setSubmitting(true)
    try {
      const { data } = await routineWorkLogApi.createLogNote(taskId, logId, newContent.trim())
      let created = data
      if (newFiles && newFiles.length > 0) {
        const { data: attachments } = await routineWorkLogApi.uploadLogNoteAttachments(taskId, logId, data.id, newFiles)
        created = { ...data, attachments }
      }
      onChange([created, ...notes])
      setNewContent('')
      setNewFiles(null)
      setShowAddForm(false)
    } finally {
      setSubmitting(false)
    }
  }

  async function handleEditSave(id: number) {
    if (!editDraft.trim()) return
    const { data } = await routineWorkLogApi.updateLogNote(taskId, logId, id, editDraft.trim())
    onChange(notes.map((n) => (n.id === id ? data : n)))
    setEditingId(null)
    setEditDraft('')
  }

  async function handleDelete(id: number) {
    await routineWorkLogApi.deleteLogNote(taskId, logId, id)
    onChange(notes.filter((n) => n.id !== id))
    setDeleteTargetId(null)
  }

  async function handleUploadAttachments(noteId: number, files: FileList) {
    const { data } = await routineWorkLogApi.uploadLogNoteAttachments(taskId, logId, noteId, files)
    onChange(notes.map((n) => (n.id === noteId ? { ...n, attachments: [...n.attachments, ...data] } : n)))
  }

  async function handleDeleteAttachment(noteId: number, attachmentId: number) {
    await routineWorkLogApi.deleteLogNoteAttachment(taskId, logId, noteId, attachmentId)
    onChange(
      notes.map((n) => (n.id === noteId ? { ...n, attachments: n.attachments.filter((a) => a.id !== attachmentId) } : n)),
    )
  }

  return (
    <div className="space-y-2 rounded-md border border-gray-100 bg-gray-50/60 p-2 dark:border-gray-800 dark:bg-gray-800/40">
      <h4 className="text-xs font-semibold text-gray-600 dark:text-gray-400">{t('routineLog.notes.title')}</h4>

      {notes.length > 0 && (
        <ul className="space-y-2">
          {notes.map((note) => {
            const isAuthor = note.createdByUserId === userId
            const canEditNote = isAdmin || (isAuthor && !logResolved)
            const canDeleteNote = isAdmin || isAuthor
            return (
              <li key={note.id} className="space-y-1 rounded-md bg-white p-2 shadow-sm dark:bg-gray-900">
                {editingId === note.id ? (
                  <div className="space-y-1">
                    <textarea
                      value={editDraft}
                      onChange={(e) => setEditDraft(e.target.value)}
                      autoFocus
                      rows={2}
                      className="w-full rounded-md border border-gray-300 px-2 py-1 text-xs focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
                    />
                    <div className="flex items-center gap-2">
                      <button
                        type="button"
                        onClick={() => handleEditSave(note.id)}
                        className="rounded-md bg-[var(--accent-600)] px-2 py-1 text-xs font-medium text-white hover:bg-[var(--accent-700)]"
                      >
                        {t('common.save')}
                      </button>
                      <button
                        type="button"
                        onClick={() => {
                          setEditingId(null)
                          setEditDraft('')
                        }}
                        className="rounded-md border border-gray-300 px-2 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                      >
                        {t('routineLog.cancel')}
                      </button>
                    </div>
                  </div>
                ) : (
                  <p className="whitespace-pre-wrap text-xs text-gray-900 dark:text-gray-100">{note.content}</p>
                )}
                <p className="text-[11px] text-gray-400 dark:text-gray-500">
                  {formatDateTime(note.createdAt)} · {note.createdByName}
                  {note.updatedAt && ` · ${t('routineLog.notes.edited')}`}
                </p>
                <NoteAttachments
                  attachments={note.attachments}
                  canManage={isAuthor}
                  canUpload={isAuthor && editingId === note.id}
                  onUpload={(files) => handleUploadAttachments(note.id, files)}
                  onDelete={(attachmentId) => handleDeleteAttachment(note.id, attachmentId)}
                  downloadPath={(attachmentId) => routineWorkLogApi.logNoteAttachmentDownloadPath(taskId, logId, note.id, attachmentId)}
                />
                {(canEditNote || canDeleteNote) && editingId !== note.id && (
                  <div className="flex justify-end gap-3">
                    {canEditNote && (
                      <button
                        type="button"
                        onClick={() => {
                          setEditingId(note.id)
                          setEditDraft(note.content)
                        }}
                        className="rounded-md border border-gray-300 px-2 py-0.5 text-[11px] font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                      >
                        {t('common.edit')}
                      </button>
                    )}
                    {canDeleteNote && (
                      <button
                        type="button"
                        onClick={() => setDeleteTargetId(note.id)}
                        className="text-[11px] text-red-600 hover:underline dark:text-red-400"
                      >
                        {t('common.delete')}
                      </button>
                    )}
                  </div>
                )}
              </li>
            )
          })}
        </ul>
      )}

      {deleteTargetId !== null && (
        <ConfirmDialog
          title={t('routineLog.notes.deleteTitle')}
          message={t('routineLog.notes.deleteMessage')}
          confirmLabel={t('common.delete')}
          onCancel={() => setDeleteTargetId(null)}
          onConfirm={() => handleDelete(deleteTargetId)}
        />
      )}

      {showAddForm ? (
        <form onSubmit={handleCreate} className="space-y-1">
          <textarea
            value={newContent}
            onChange={(e) => setNewContent(e.target.value)}
            autoFocus
            rows={2}
            placeholder={t('routineLog.notes.placeholder')}
            className="w-full rounded-md border border-gray-300 px-2 py-1 text-xs focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
          />
          <input
            type="file"
            multiple
            accept={ATTACHMENT_ACCEPT}
            onChange={(e) => {
              const problem = validateAttachmentFiles(e.target.files)
              setFileError(problem)
              setNewFiles(problem ? null : e.target.files)
              if (problem) e.target.value = ''
            }}
            className="w-full text-[11px] text-gray-600 file:mr-2 file:rounded-md file:border file:border-gray-300 file:bg-white file:px-1.5 file:py-0.5 file:text-[11px] file:font-medium file:text-gray-700 hover:file:bg-gray-100 dark:text-gray-400 dark:file:border-gray-700 dark:file:bg-gray-800 dark:file:text-gray-300"
          />
          {fileError && <p className="text-xs text-red-600 dark:text-red-400">{fileError}</p>}
          <div className="flex items-center gap-2">
            <button
              type="submit"
              disabled={submitting}
              className="rounded-md bg-[var(--accent-600)] px-2 py-1 text-xs font-medium text-white hover:bg-[var(--accent-700)] disabled:opacity-50"
            >
              {submitting ? t('routineLog.notes.saving') : t('common.save')}
            </button>
            <button
              type="button"
              onClick={() => {
                setShowAddForm(false)
                setNewContent('')
                setNewFiles(null)
              }}
              className="rounded-md border border-gray-300 px-2 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
            >
              {t('routineLog.cancel')}
            </button>
          </div>
        </form>
      ) : (
        <button
          type="button"
          onClick={() => setShowAddForm(true)}
          className="rounded-md border border-gray-300 px-2 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
        >
          {t('routineLog.notes.add')}
        </button>
      )}
    </div>
  )
}

export default function RoutineWorkLogSection({
  taskId,
  task,
  canEdit,
  userId,
  isAdmin,
  users,
  onAssigneesAdded,
  onTaskResolved,
  resolutionPortalNode,
}: Props) {
  const { t } = useTranslation()
  const { timeFormat } = useDateFormat()
  const [logs, setLogs] = useState<RoutineWorkLog[]>([])
  const [loading, setLoading] = useState(true)
  const [showAddForm, setShowAddForm] = useState(false)
  const [newNote, setNewNote] = useState('')
  const [newDescription, setNewDescription] = useState('')
  const [newFiles, setNewFiles] = useState<FileList | null>(null)
  const [fileError, setFileError] = useState<string | null>(null)
  const [extraAssigneeIds, setExtraAssigneeIds] = useState<number[]>([])
  const [submitting, setSubmitting] = useState(false)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [editNoteDraft, setEditNoteDraft] = useState('')
  const [editDescriptionDraft, setEditDescriptionDraft] = useState('')
  const [editAssigneeIds, setEditAssigneeIds] = useState<number[]>([])
  const [deleteLogTargetId, setDeleteLogTargetId] = useState<number | null>(null)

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

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    routineWorkLogApi.getWorkLogs(taskId).then(({ data }) => {
      if (!cancelled) setLogs(data)
    }).finally(() => {
      if (!cancelled) setLoading(false)
    })
    return () => {
      cancelled = true
    }
  }, [taskId])

  function resetAddForm() {
    setNewNote('')
    setNewDescription('')
    setNewFiles(null)
    setExtraAssigneeIds([])
    setShowAddForm(false)
  }

  // Adding or reopening a record means the task isn't actually finished anymore —
  // the backend already un-resolves it, this just pulls the fresh task into view.
  async function refreshTaskIfResolved() {
    if (!task.isResolved) return
    const { data } = await tasksApi.getTask(taskId)
    onTaskResolved(data)
  }

  async function handleCreate(event: FormEvent) {
    event.preventDefault()
    if (!newNote.trim()) return
    setSubmitting(true)
    try {
      const { data } = await routineWorkLogApi.createWorkLog(
        taskId,
        newNote.trim(),
        newDescription.trim() || null,
        extraAssigneeIds,
      )
      let created = data
      if (newFiles && newFiles.length > 0) {
        const { data: note } = await routineWorkLogApi.createLogNote(taskId, data.id, newNote.trim())
        const { data: attachments } = await routineWorkLogApi.uploadLogNoteAttachments(taskId, data.id, note.id, newFiles)
        created = { ...data, notes: [{ ...note, attachments }, ...data.notes] }
      }
      setLogs((prev) => [created, ...prev])
      if (extraAssigneeIds.length > 0) {
        onAssigneesAdded?.(users.filter((u) => extraAssigneeIds.includes(u.id)))
      }
      await refreshTaskIfResolved()
      resetAddForm()
    } finally {
      setSubmitting(false)
    }
  }

  async function handleDelete(id: number) {
    await routineWorkLogApi.deleteWorkLog(taskId, id)
    setLogs((prev) => prev.filter((l) => l.id !== id))
    setDeleteLogTargetId(null)
  }

  async function handleEditSave(id: number) {
    if (!editNoteDraft.trim()) return
    const { data } = await routineWorkLogApi.updateWorkLog(
      taskId,
      id,
      editNoteDraft.trim(),
      editDescriptionDraft.trim() || null,
      editAssigneeIds,
    )
    setLogs((prev) => prev.map((l) => (l.id === id ? data : l)))
    if (editAssigneeIds.length > 0) {
      onAssigneesAdded?.(users.filter((u) => editAssigneeIds.includes(u.id)))
    }
    setEditingId(null)
    setEditNoteDraft('')
    setEditDescriptionDraft('')
    setEditAssigneeIds([])
  }

  async function handleMyTaskConfirm(report: string) {
    const { data } = await tasksApi.setMyTaskResolution(taskId, true, report.trim() || null)
    onTaskResolved(data)
  }

  async function handleMyTaskReopen() {
    const { data } = await tasksApi.setMyTaskResolution(taskId, false)
    onTaskResolved(data)
  }

  // Zorla sonuçlandırma, altta hâlâ açık iş akışı kaydı olsa bile ana günlük işi
  // sonuçlandırır — backend açık kayıtları da otomatik olarak sonuçlandırıyor.
  async function handleForceResolveTask(report: string | null) {
    const { data } = await tasksApi.forceResolveTask(taskId, true, report)
    onTaskResolved(data)
    const { data: freshLogs } = await routineWorkLogApi.getWorkLogs(taskId)
    setLogs(freshLogs)
  }

  async function handleForceReopenTask() {
    const { data } = await tasksApi.forceResolveTask(taskId, false)
    onTaskResolved(data)
  }

  async function handleMyLogConfirm(logId: number, report: string) {
    const { data } = await routineWorkLogApi.setMyLogResolution(taskId, logId, true, report.trim() || null)
    setLogs((prev) => prev.map((l) => (l.id === logId ? data : l)))
  }

  async function handleMyLogReopen(logId: number) {
    const { data } = await routineWorkLogApi.setMyLogResolution(taskId, logId, false, null)
    setLogs((prev) => prev.map((l) => (l.id === logId ? data : l)))
    await refreshTaskIfResolved()
  }

  async function handleForceResolveLog(logId: number, report: string | null) {
    const { data } = await routineWorkLogApi.forceResolveLog(taskId, logId, true, report)
    setLogs((prev) => prev.map((l) => (l.id === logId ? data : l)))
  }

  async function handleForceReopenLog(logId: number) {
    const { data } = await routineWorkLogApi.forceResolveLog(taskId, logId, false, null)
    setLogs((prev) => prev.map((l) => (l.id === logId ? data : l)))
    await refreshTaskIfResolved()
  }

  const isTaskApprover = task.assignees.some((a) => a.id === userId)
  const myTaskEntry = task.resolutions.find((r) => r.userId === userId)

  return (
    <div className="space-y-2">
      <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">{t('routineLog.title')}</h2>

      {resolutionPortalNode &&
        (isTaskApprover || isAdmin || task.resolutions.length > 0 || task.isResolved) &&
        createPortal(
          <div className="space-y-2 rounded-xl border border-gray-200 bg-white p-3 shadow-sm dark:border-gray-800 dark:bg-gray-900">
            {task.isResolved && (
              <div className="flex flex-wrap items-center gap-2 rounded-md border border-emerald-200 bg-emerald-50 px-3 py-2 text-xs font-medium text-emerald-800 dark:border-emerald-900 dark:bg-emerald-950/40 dark:text-emerald-300">
                <span>{t('routineLog.status.resolved')}</span>
                {task.resolvedAt && <span>· {formatDateTime(task.resolvedAt)}</span>}
                {task.resolvedBy && <span>· {t('routineLog.forcedResolvedBy', { name: displayName(task.resolvedBy) })}</span>}
              </div>
            )}
            {task.isResolved && task.resultNote && (
              <p className="rounded-md bg-gray-50 px-3 py-2 text-sm text-gray-700 dark:bg-gray-800 dark:text-gray-300">
                {task.resultNote}
              </p>
            )}
            {!task.isResolved && task.reopenedAt && (
              <div className="flex flex-wrap items-center gap-2 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-xs font-medium text-red-800 dark:border-red-900 dark:bg-red-950/40 dark:text-red-300">
                <span>{t('routineLog.forcedReopened')}</span>
                <span>· {formatDateTime(task.reopenedAt)}</span>
                {task.reopenedBy && <span>· {displayName(task.reopenedBy)}</span>}
              </div>
            )}
            {task.resolutions.length > 0 && <ResolutionList resolutions={task.resolutions} />}
            {(isTaskApprover || isAdmin) && (
              <div className="flex flex-wrap items-center justify-end gap-2">
                {isTaskApprover && (
                  <MyResolutionControl
                    myEntry={myTaskEntry}
                    reportRequired={!isAdmin}
                    onConfirm={handleMyTaskConfirm}
                    onReopen={handleMyTaskReopen}
                  />
                )}
                {isAdmin && (
                  <ForceResolutionControl
                    isResolved={task.isResolved}
                    onForceResolve={handleForceResolveTask}
                    onForceReopen={handleForceReopenTask}
                  />
                )}
              </div>
            )}
          </div>,
          resolutionPortalNode,
        )}

      {deleteLogTargetId !== null && (
        <ConfirmDialog
          title={t('routineLog.deleteTitle')}
          message={t('routineLog.deleteMessage')}
          confirmLabel={t('common.delete')}
          onCancel={() => setDeleteLogTargetId(null)}
          onConfirm={() => handleDelete(deleteLogTargetId)}
        />
      )}

      <div className="space-y-3 rounded-xl border border-gray-200 bg-gray-50/60 p-3 dark:border-gray-800 dark:bg-gray-800/40">
      {loading ? (
        <p className="text-sm text-gray-400 dark:text-gray-500">{t('common.loading')}</p>
      ) : (
        <>
          {logs.length === 0 && <p className="text-sm text-gray-400 dark:text-gray-500">{t('routineLog.empty')}</p>}

          <ul className="space-y-3">
            {logs.map((log) => {
              const isLogApprover = log.assignees.some((a) => a.id === userId)
              const myLogEntry = log.resolutions.find((r) => r.userId === userId)

              return (
                <li
                  key={log.id}
                  className="space-y-2 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900"
                >
                  {editingId === log.id ? (
                    <div className="space-y-2">
                      <input
                        value={editNoteDraft}
                        onChange={(e) => setEditNoteDraft(e.target.value)}
                        autoFocus
                        className="w-full rounded-md border border-gray-300 px-2 py-1 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
                      />
                      <textarea
                        value={editDescriptionDraft}
                        onChange={(e) => setEditDescriptionDraft(e.target.value)}
                        placeholder={t('routineLog.descriptionOptional')}
                        rows={2}
                        className="w-full rounded-md border border-gray-300 px-2 py-1 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
                      />
                      <div className="flex w-48 flex-col gap-1">
                        <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('routineLog.extraAssignees')}</label>
                        <AssigneeMultiSelect users={users} selectedIds={editAssigneeIds} onChange={setEditAssigneeIds} />
                      </div>
                    </div>
                  ) : (
                    <div className="flex items-start justify-between gap-3">
                      <div className="space-y-1">
                        <p className="text-sm text-gray-900 dark:text-gray-100">{log.note}</p>
                        {log.description && (
                          <p className="whitespace-pre-wrap text-sm text-gray-600 dark:text-gray-400">{log.description}</p>
                        )}
                      </div>
                      <span
                        className={`shrink-0 rounded-full px-2 py-0.5 text-xs font-medium ${
                          log.isResolved
                            ? 'bg-emerald-100 text-emerald-800 dark:bg-emerald-900/40 dark:text-emerald-300'
                            : 'bg-amber-100 text-amber-800 dark:bg-amber-900/40 dark:text-amber-300'
                        }`}
                      >
                        {log.isResolved ? t('routineLog.status.resolved') : t('routineLog.status.inProgress')}
                      </span>
                    </div>
                  )}

                  <p className="text-xs text-gray-400 dark:text-gray-500">
                    {formatDateTime(log.createdAt)}
                    {log.createdByName && ` · ${log.createdByName}`}
                  </p>

                  {log.isResolved && log.resultNote && (
                    <p className="rounded-md bg-gray-50 px-3 py-2 text-sm text-gray-700 dark:bg-gray-800 dark:text-gray-300">
                      {log.resultNote}
                    </p>
                  )}
                  {log.isResolved && log.resolvedByName && (
                    <p className="text-xs text-gray-400 dark:text-gray-500">
                      {t('routineLog.forcedResolvedBy', { name: log.resolvedByName })}{log.resolvedAt && ` · ${formatDateTime(log.resolvedAt)}`}
                    </p>
                  )}
                  {!log.isResolved && log.reopenedAt && (
                    <p className="text-xs text-red-600 dark:text-red-400">
                      {log.reopenedByName ? t('routineLog.forcedReopenedBy', { name: log.reopenedByName }) : t('routineLog.forcedReopened')} · {formatDateTime(log.reopenedAt)}
                    </p>
                  )}

                  <div className="rounded-md border border-gray-100 bg-gray-50/60 p-2 dark:border-gray-800 dark:bg-gray-800/40">
                    <ResolutionList resolutions={log.resolutions} />
                  </div>

                  <div className="flex flex-wrap items-center gap-2 pt-1">
                    {isLogApprover && (
                      <MyResolutionControl
                        myEntry={myLogEntry}
                        reportRequired={!isAdmin}
                        onConfirm={(report) => handleMyLogConfirm(log.id, report)}
                        onReopen={() => handleMyLogReopen(log.id)}
                      />
                    )}
                    {isAdmin && (
                      <ForceResolutionControl
                        isResolved={log.isResolved}
                        onForceResolve={(report) => handleForceResolveLog(log.id, report)}
                        onForceReopen={() => handleForceReopenLog(log.id)}
                      />
                    )}
                  </div>

                  <LogNotes
                    taskId={taskId}
                    logId={log.id}
                    notes={log.notes}
                    userId={userId}
                    logResolved={log.isResolved}
                    isAdmin={isAdmin}
                    onChange={(notes) => setLogs((prev) => prev.map((l) => (l.id === log.id ? { ...l, notes } : l)))}
                  />

                  {canEdit && (
                    <div className="flex justify-end gap-3 pt-1">
                      {editingId === log.id ? (
                        <>
                          <button
                            type="button"
                            onClick={() => handleEditSave(log.id)}
                            className="rounded-md bg-[var(--accent-600)] px-3 py-1 text-xs font-medium text-white hover:bg-[var(--accent-700)]"
                          >
                            {t('common.save')}
                          </button>
                          <button
                            type="button"
                            onClick={() => {
                              setEditingId(null)
                              setEditNoteDraft('')
                              setEditDescriptionDraft('')
                              setEditAssigneeIds([])
                            }}
                            className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                          >
                            {t('routineLog.cancel')}
                          </button>
                        </>
                      ) : (
                        <>
                          {!log.isResolved && (
                            <button
                              type="button"
                              onClick={() => {
                                setEditingId(log.id)
                                setEditNoteDraft(log.note)
                                setEditDescriptionDraft(log.description ?? '')
                                setEditAssigneeIds([])
                              }}
                              className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                            >
                              {t('common.edit')}
                            </button>
                          )}
                          <button
                            type="button"
                            onClick={() => setDeleteLogTargetId(log.id)}
                            className="text-xs text-red-600 hover:underline dark:text-red-400"
                          >
                            {t('common.delete')}
                          </button>
                        </>
                      )}
                    </div>
                  )}
                </li>
              )
            })}
          </ul>

          {canEdit &&
            (showAddForm ? (
              <form
                onSubmit={handleCreate}
                className="space-y-2 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900"
              >
                <div className="flex flex-col gap-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('routineLog.form.task')}</label>
                  <input
                    value={newNote}
                    onChange={(e) => setNewNote(e.target.value)}
                    autoFocus
                    placeholder={t('routineLog.form.taskPlaceholder')}
                    className="rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
                  />
                </div>

                <div className="flex flex-col gap-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('routineLog.form.description')}</label>
                  <textarea
                    value={newDescription}
                    onChange={(e) => setNewDescription(e.target.value)}
                    rows={2}
                    placeholder={t('routineLog.form.descriptionPlaceholder')}
                    className="rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
                  />
                </div>

                <div className="flex flex-col gap-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('routineLog.form.fileOptional')}</label>
                  <input
                    type="file"
                    multiple
                    accept={ATTACHMENT_ACCEPT}
                    onChange={(e) => {
                      const problem = validateAttachmentFiles(e.target.files)
                      setFileError(problem)
                      setNewFiles(problem ? null : e.target.files)
                      if (problem) e.target.value = ''
                    }}
                    className="text-xs text-gray-600 file:mr-2 file:rounded-md file:border file:border-gray-300 file:bg-white file:px-2 file:py-1 file:text-xs file:font-medium file:text-gray-700 hover:file:bg-gray-100 dark:text-gray-400 dark:file:border-gray-700 dark:file:bg-gray-800 dark:file:text-gray-300"
                  />
                  {fileError && <p className="text-xs text-red-600 dark:text-red-400">{fileError}</p>}
                </div>

                <div className="flex flex-wrap items-end gap-2">
                  <div className="flex w-48 flex-col gap-1">
                    <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('routineLog.extraAssignees')}</label>
                    <AssigneeMultiSelect users={users} selectedIds={extraAssigneeIds} onChange={setExtraAssigneeIds} />
                  </div>
                  <button
                    type="submit"
                    disabled={submitting}
                    className="rounded-md bg-[var(--accent-600)] px-3 py-1.5 text-sm font-medium text-white hover:bg-[var(--accent-700)] disabled:opacity-50"
                  >
                    {t('common.save')}
                  </button>
                  <button
                    type="button"
                    onClick={resetAddForm}
                    className="rounded-md border border-gray-300 px-3 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                  >
                    {t('routineLog.cancel')}
                  </button>
                </div>
              </form>
            ) : (
              <button
                type="button"
                onClick={() => setShowAddForm(true)}
                className="rounded-md bg-[var(--accent-600)] px-3 py-1.5 text-sm font-medium text-white hover:bg-[var(--accent-700)]"
              >
                {t('routineLog.addEntry')}
              </button>
            ))}
        </>
      )}
      </div>
    </div>
  )
}
