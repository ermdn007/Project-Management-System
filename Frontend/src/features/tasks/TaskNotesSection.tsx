import { ATTACHMENT_ACCEPT, validateAttachmentFiles } from '../../lib/attachmentFiles'
import { useEffect, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import ConfirmDialog from '../../components/ConfirmDialog'
import { useAuth } from '../../context/AuthContext'
import { useDateFormat } from '../../context/DateFormatContext'
import NoteAttachments from './NoteAttachments'
import * as taskNotesApi from './taskNotesApi'
import type { TaskNote } from './types'
import { dateLocale } from '../../lib/dateLocale'

interface Props {
  taskId: number
  userId: number | null
  taskResolved: boolean
  isAdmin: boolean
}

export default function TaskNotesSection({ taskId, userId, taskResolved, isAdmin }: Props) {
  const { t } = useTranslation()
  const { timeFormat } = useDateFormat()
  const { role } = useAuth()
  const [notes, setNotes] = useState<TaskNote[]>([])
  const [loading, setLoading] = useState(true)
  const [expanded, setExpanded] = useState(false)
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

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    taskNotesApi.getNotes(taskId).then(({ data }) => {
      if (!cancelled) setNotes(data)
    }).finally(() => {
      if (!cancelled) setLoading(false)
    })
    return () => {
      cancelled = true
    }
  }, [taskId])

  async function handleCreate(event: FormEvent) {
    event.preventDefault()
    if (!newContent.trim()) return
    setSubmitting(true)
    try {
      const { data } = await taskNotesApi.createNote(taskId, newContent.trim())
      let created = data
      if (newFiles && newFiles.length > 0) {
        const { data: attachments } = await taskNotesApi.uploadAttachments(taskId, data.id, newFiles)
        created = { ...data, attachments }
      }
      setNotes((prev) => [created, ...prev])
      setNewContent('')
      setNewFiles(null)
      setShowAddForm(false)
    } finally {
      setSubmitting(false)
    }
  }

  async function handleEditSave(id: number) {
    if (!editDraft.trim()) return
    const { data } = await taskNotesApi.updateNote(taskId, id, editDraft.trim())
    setNotes((prev) => prev.map((n) => (n.id === id ? data : n)))
    setEditingId(null)
    setEditDraft('')
  }

  async function handleDelete(id: number) {
    await taskNotesApi.deleteNote(taskId, id)
    setNotes((prev) => prev.filter((n) => n.id !== id))
    setDeleteTargetId(null)
  }

  async function handleUploadAttachments(noteId: number, files: FileList) {
    const { data } = await taskNotesApi.uploadAttachments(taskId, noteId, files)
    setNotes((prev) => prev.map((n) => (n.id === noteId ? { ...n, attachments: [...n.attachments, ...data] } : n)))
  }

  async function handleDeleteAttachment(noteId: number, attachmentId: number) {
    await taskNotesApi.deleteAttachment(taskId, noteId, attachmentId)
    setNotes((prev) =>
      prev.map((n) => (n.id === noteId ? { ...n, attachments: n.attachments.filter((a) => a.id !== attachmentId) } : n)),
    )
  }

  return (
    <div className="space-y-2">
      <div className="flex items-center justify-between gap-2">
        <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">
          {notes.length > 0 ? t('taskNotes.titleWithCount', { total: notes.length }) : t('taskNotes.title')}
        </h2>
        <button
          type="button"
          onClick={() => setExpanded((prev) => !prev)}
          className="rounded-md border border-gray-300 px-2.5 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
        >
          {expanded ? t('taskNotes.hide') : t('taskNotes.show')}
        </button>
      </div>

      {expanded && (loading ? (
        <p className="text-sm text-gray-400 dark:text-gray-500">{t('common.loading')}</p>
      ) : (
        <>
          {notes.length === 0 && <p className="text-sm text-gray-400 dark:text-gray-500">{t('taskNotes.empty')}</p>}

          {notes.length > 0 && (
            <ul className="divide-y divide-gray-100 overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm dark:divide-gray-800 dark:border-gray-800 dark:bg-gray-900">
              {notes.map((note) => {
                const isAuthor = note.createdByUserId === userId
                const canEditNote = isAdmin || (isAuthor && !taskResolved)
                const canDeleteNote = isAdmin || isAuthor
                return (
                  <li key={note.id} className="space-y-2 p-4">
                    {editingId === note.id ? (
                      <div className="space-y-2">
                        <textarea
                          value={editDraft}
                          onChange={(e) => setEditDraft(e.target.value)}
                          autoFocus
                          rows={2}
                          className="w-full rounded-md border border-gray-300 px-2 py-1 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
                        />
                        <div className="flex items-center gap-2">
                          <button
                            type="button"
                            onClick={() => handleEditSave(note.id)}
                            className="rounded-md bg-[var(--accent-600)] px-3 py-1 text-xs font-medium text-white hover:bg-[var(--accent-700)]"
                          >
                            {t('common.save')}
                          </button>
                          <button
                            type="button"
                            onClick={() => {
                              setEditingId(null)
                              setEditDraft('')
                            }}
                            className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                          >
                            {t('taskNotes.cancel')}
                          </button>
                        </div>
                      </div>
                    ) : (
                      <p className="whitespace-pre-wrap text-sm text-gray-900 dark:text-gray-100">{note.content}</p>
                    )}

                    <p className="text-xs text-gray-400 dark:text-gray-500">
                      {formatDateTime(note.createdAt)} · {note.createdByName}
                      {note.updatedAt && ` · ${t('taskNotes.edited')}`}
                    </p>

                    <NoteAttachments
                      attachments={note.attachments}
                      canManage={isAuthor}
                      canUpload={isAuthor && editingId === note.id}
                      onUpload={(files) => handleUploadAttachments(note.id, files)}
                      onDelete={(attachmentId) => handleDeleteAttachment(note.id, attachmentId)}
                      downloadPath={(attachmentId) => taskNotesApi.attachmentDownloadPath(taskId, note.id, attachmentId)}
                    />

                    {(canEditNote || canDeleteNote) && editingId !== note.id && (
                      <div className="flex justify-end gap-3 pt-1">
                        {canEditNote && (
                          <button
                            type="button"
                            onClick={() => {
                              setEditingId(note.id)
                              setEditDraft(note.content)
                            }}
                            className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                          >
                            {t('common.edit')}
                          </button>
                        )}
                        {canDeleteNote && (
                          <button
                            type="button"
                            onClick={() => setDeleteTargetId(note.id)}
                            className="text-xs text-red-600 hover:underline dark:text-red-400"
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
              title={t('taskNotes.deleteTitle')}
              message={t('taskNotes.deleteMessage')}
              confirmLabel={t('common.delete')}
              onCancel={() => setDeleteTargetId(null)}
              onConfirm={() => handleDelete(deleteTargetId)}
            />
          )}

          {showAddForm ? (
            <form
              onSubmit={handleCreate}
              className="space-y-2 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900"
            >
              <textarea
                value={newContent}
                onChange={(e) => setNewContent(e.target.value)}
                autoFocus
                rows={2}
                placeholder={t('taskNotes.placeholder')}
                className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
              />
              <div className="flex flex-col gap-1">
                <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('taskNotes.fileOptional')}</label>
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
              <div className="flex items-center gap-2">
                <button
                  type="submit"
                  disabled={submitting}
                  className="rounded-md bg-[var(--accent-600)] px-3 py-1.5 text-sm font-medium text-white hover:bg-[var(--accent-700)] disabled:opacity-50"
                >
                  {submitting ? t('taskNotes.saving') : t('common.save')}
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setShowAddForm(false)
                    setNewContent('')
                    setNewFiles(null)
                  }}
                  className="rounded-md border border-gray-300 px-3 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                >
                  {t('taskNotes.cancel')}
                </button>
              </div>
            </form>
          ) : role === 'Ziyaretci' ? null : (
            // Ziyaretçi yalnızca görüntüler; sunucu da not oluşturmayı reddeder (B-10).
            <button
              type="button"
              onClick={() => setShowAddForm(true)}
              className="rounded-md bg-[var(--accent-600)] px-3 py-1.5 text-sm font-medium text-white hover:bg-[var(--accent-700)]"
            >
              {t('taskNotes.addNote')}
            </button>
          )}
        </>
      ))}
    </div>
  )
}
