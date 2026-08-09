import { useState, type FormEvent } from 'react'
import DateField from '../../components/DateField'
import AssigneeMultiSelect from './AssigneeMultiSelect'
import { PRIORITY_LABELS, type Priority, type Status, type TaskPayload, type UserSummary } from './types'

interface Props {
  statuses: Status[]
  users: UserSummary[]
  onCreate: (payload: TaskPayload) => Promise<void>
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
  const [title, setTitle] = useState('')
  const [statusId, setStatusId] = useState<number | ''>('')
  const [priority, setPriority] = useState<Priority>('Orta')
  const [startDate, setStartDate] = useState<string | null>(null)
  const [endDate, setEndDate] = useState<string | null>(null)
  const [assigneeIds, setAssigneeIds] = useState<number[]>([])
  const [description, setDescription] = useState('')
  const [dutyDescription, setDutyDescription] = useState('')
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
      await onCreate({
        title: title.trim(),
        statusId: effectiveStatusId,
        priority,
        startDate,
        endDate,
        assigneeUserIds: assigneeIds,
        ...(parentTaskId !== undefined ? { parentTaskId } : {}),
        isRoutine: hideStatusAndPriority,
        ...(hideStatusAndPriority
          ? { description: description.trim() || null, dutyDescription: dutyDescription.trim() || null }
          : {}),
      })
      setTitle('')
      setPriority('Orta')
      setStartDate(null)
      setEndDate(null)
      setAssigneeIds([])
      setDescription('')
      setDutyDescription('')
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
          title="Vazgeç"
          className="absolute right-2 top-2 rounded px-1.5 py-0.5 text-sm text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:text-gray-500 dark:hover:bg-gray-800 dark:hover:text-gray-300"
        >
          ✕
        </button>
      )}

      <div className="flex min-w-48 flex-1 flex-col gap-1">
        <label className="text-xs font-medium text-gray-600 dark:text-gray-400">Görev başlığı</label>
        <input
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          required
          placeholder="Yeni görev ekle..."
          className="rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
        />
      </div>

      {!hideStatusAndPriority && (
        <>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-gray-600 dark:text-gray-400">Durum</label>
            <select
              value={effectiveStatusId ?? ''}
              onChange={(e) => setStatusId(Number(e.target.value))}
              className="rounded-md border border-gray-300 px-2 py-1.5 text-sm dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            >
              {statuses.map((status) => (
                <option key={status.id} value={status.id}>
                  {status.name}
                </option>
              ))}
            </select>
          </div>

          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-gray-600 dark:text-gray-400">Öncelik</label>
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
          <label className="text-xs font-medium text-gray-600 dark:text-gray-400">Başlangıç</label>
          <DateField value={startDate} onChange={setStartDate} />
        </div>
      )}

      <div className="flex flex-col gap-1">
        <label className="text-xs font-medium text-gray-600 dark:text-gray-400">Bitiş</label>
        <DateField value={endDate} onChange={setEndDate} />
      </div>

      <div className="flex w-40 flex-col gap-1">
        <label className="text-xs font-medium text-gray-600 dark:text-gray-400">Atananlar</label>
        <AssigneeMultiSelect users={users} selectedIds={assigneeIds} onChange={setAssigneeIds} />
      </div>

      {hideStatusAndPriority && (
        <>
          <div className="flex w-full min-w-48 flex-col gap-1">
            <label className="text-xs font-medium text-gray-600 dark:text-gray-400">Açıklama</label>
            <textarea
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              rows={2}
              className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            />
          </div>

          <div className="flex w-full min-w-48 flex-col gap-1">
            <label className="text-xs font-medium text-gray-600 dark:text-gray-400">Görev</label>
            <textarea
              value={dutyDescription}
              onChange={(e) => setDutyDescription(e.target.value)}
              rows={2}
              className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            />
          </div>
        </>
      )}

      <button
        type="submit"
        disabled={submitting}
        className="rounded-md bg-[var(--accent-600)] px-4 py-1.5 text-sm font-medium text-white hover:bg-[var(--accent-700)] disabled:opacity-50"
      >
        Ekle
      </button>
    </form>
  )
}
