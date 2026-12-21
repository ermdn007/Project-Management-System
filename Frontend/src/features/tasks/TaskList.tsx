import { useRef, useState, type DragEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Circle, Lock } from 'lucide-react'
import ConfirmDialog from '../../components/ConfirmDialog'
import { useTheme } from '../../context/ThemeContext'
import { paletteTint } from '../../lib/colorAdapt'
import { displayName } from '../../lib/userDisplay'
import type { TaskItem } from './types'

function initials(name: string) {
  return name.trim().slice(0, 2).toUpperCase()
}

interface Props {
  tasks: TaskItem[]
  onDelete: (id: number) => void
  onReorder?: (draggedId: number, targetId: number) => void
  /** Notified when a card starts/stops being dragged, so a parent can support dropping onto a different column. */
  onDragStartTask?: (id: number) => void
  onDragEndTask?: () => void
  /** Render all tasks inside a single shared bubble instead of one card per task. */
  bubbled?: boolean
  /** Background tint for the shared bubble (only used when bubbled is true). */
  bubbleColor?: string | null
  /** Visual style for bubbled rows: 'card' (left-accent cards, Proje Takibi) or 'dense' (compact table with assignee avatars, Günlük Görevler). */
  variant?: 'card' | 'dense'
}

export default function TaskList({
  tasks,
  onDelete,
  onReorder,
  onDragStartTask,
  onDragEndTask,
  bubbled,
  bubbleColor,
  variant = 'card',
}: Props) {
  const { t } = useTranslation()
  const { mode } = useTheme()
  const isDark = mode === 'dark'
  const [confirmDeleteId, setConfirmDeleteId] = useState<number | null>(null)
  const draggedId = useRef<number | null>(null)
  const confirmTask = tasks.find((t) => t.id === confirmDeleteId) ?? null

  if (tasks.length === 0) {
    return (
      <p className="rounded-xl border border-dashed border-gray-300 p-8 text-center text-sm text-gray-500 dark:border-gray-700 dark:text-gray-400">
        {t('taskList.empty')}
      </p>
    )
  }

  function handleDragStart(event: DragEvent<HTMLDivElement>, taskId: number) {
    draggedId.current = taskId
    onDragStartTask?.(taskId)

    const original = event.currentTarget
    const rect = original.getBoundingClientRect()
    const clone = original.cloneNode(true) as HTMLElement
    clone.style.width = `${rect.width}px`
    clone.style.position = 'fixed'
    clone.style.top = '-9999px'
    clone.style.left = '-9999px'
    clone.style.opacity = '0.6'
    clone.style.pointerEvents = 'none'
    document.body.appendChild(clone)
    event.dataTransfer.setDragImage(clone, event.clientX - rect.left, event.clientY - rect.top)
    setTimeout(() => document.body.removeChild(clone), 0)
  }

  const rows = tasks.map((task) => (
    <div
      key={task.id}
      draggable={!!onReorder}
      onDragStart={onReorder ? (e) => handleDragStart(e, task.id) : undefined}
      onDragEnd={() => {
        onDragEndTask?.()
      }}
      onDragOver={(e) => {
        if (onReorder) e.preventDefault()
      }}
      onDrop={() => {
        if (onReorder && draggedId.current !== null) {
          onReorder(draggedId.current, task.id)
          draggedId.current = null
        }
      }}
      style={!bubbled ? paletteTint(task.status.color, isDark) : undefined}
      className={
        (bubbled
          ? 'flex items-center justify-between gap-3 px-4 py-3'
          : 'flex items-center justify-between gap-3 rounded-xl border border-gray-200 bg-white px-4 py-3 shadow-sm dark:border-gray-800 dark:bg-gray-900') +
        (onReorder ? ' cursor-move' : '')
      }
    >
      <Link
        to={`/tasks/${task.id}`}
        draggable={false}
        className="flex min-w-0 flex-1 items-center gap-1.5 truncate text-sm font-medium text-gray-900 hover:underline dark:text-gray-100"
      >
        {task.isPrivate && <Lock size={12} strokeWidth={2} className="shrink-0 text-gray-400 dark:text-gray-500" />}
        <span className="truncate">{task.title}</span>
      </Link>
      <div className="flex shrink-0 items-center gap-2">
        <Link
          to={`/tasks/${task.id}`}
          draggable={false}
          className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
        >
          {t('taskList.details')}
        </Link>
        <button
          type="button"
          onClick={() => setConfirmDeleteId(task.id)}
          title={t('common.delete')}
          className="flex h-6 w-6 items-center justify-center rounded-full text-red-600 hover:bg-red-50 dark:text-red-400 dark:hover:bg-red-950/40"
        >
          ×
        </button>
      </div>
    </div>
  ))

  return (
    <>
      {bubbled && variant === 'card' ? (
        <div className="space-y-2">
          {tasks.map((task) => (
            <div
              key={task.id}
              draggable={!!onReorder}
              onDragStart={onReorder ? (e) => handleDragStart(e, task.id) : undefined}
              onDragEnd={() => onDragEndTask?.()}
              onDragOver={(e) => {
                if (onReorder) e.preventDefault()
              }}
              onDrop={() => {
                if (onReorder && draggedId.current !== null) {
                  onReorder(draggedId.current, task.id)
                  draggedId.current = null
                }
              }}
              style={{ borderLeftColor: bubbleColor ?? '#9ca3af' }}
              className={`flex items-center justify-between gap-3 rounded-lg border border-l-4 border-gray-200 bg-white px-3 py-2.5 shadow-sm dark:border-gray-800 dark:bg-gray-900 ${onReorder ? 'cursor-move' : ''}`}
            >
              <Link
                to={`/tasks/${task.id}`}
                draggable={false}
                className="flex min-w-0 flex-1 items-center gap-1.5 truncate text-sm font-medium text-gray-900 hover:underline dark:text-gray-100"
              >
                {task.isPrivate && <Lock size={12} strokeWidth={2} className="shrink-0 text-gray-400 dark:text-gray-500" />}
                <span className="truncate">{task.title}</span>
              </Link>
              <div className="flex shrink-0 items-center gap-2">
                <Link
                  to={`/tasks/${task.id}`}
                  draggable={false}
                  className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                >
                  {t('taskList.details')}
                </Link>
                <button
                  type="button"
                  onClick={() => setConfirmDeleteId(task.id)}
                  title={t('common.delete')}
                  className="flex h-6 w-6 items-center justify-center rounded-full text-red-600 hover:bg-red-50 dark:text-red-400 dark:hover:bg-red-950/40"
                >
                  ×
                </button>
              </div>
            </div>
          ))}
        </div>
      ) : bubbled && variant === 'dense' ? (
        <div className="overflow-hidden rounded-xl border border-gray-200 bg-white dark:border-gray-800 dark:bg-gray-900">
          {tasks.map((task, i) => (
            <div
              key={task.id}
              draggable={!!onReorder}
              onDragStart={onReorder ? (e) => handleDragStart(e, task.id) : undefined}
              onDragEnd={() => onDragEndTask?.()}
              onDragOver={(e) => {
                if (onReorder) e.preventDefault()
              }}
              onDrop={() => {
                if (onReorder && draggedId.current !== null) {
                  onReorder(draggedId.current, task.id)
                  draggedId.current = null
                }
              }}
              className={`flex items-center gap-3 px-3 py-2.5 hover:bg-gray-50 dark:hover:bg-gray-800/60 ${i !== 0 ? 'border-t border-gray-100 dark:border-gray-800' : ''} ${onReorder ? 'cursor-move' : ''}`}
            >
              <Circle size={16} strokeWidth={2} style={{ color: bubbleColor ?? '#9ca3af' }} className="shrink-0" />
              <Link
                to={`/tasks/${task.id}`}
                draggable={false}
                className="flex min-w-0 flex-1 items-center gap-1.5 truncate text-sm font-medium text-gray-900 hover:underline dark:text-gray-100"
              >
                {task.isPrivate && <Lock size={12} strokeWidth={2} className="shrink-0 text-gray-400 dark:text-gray-500" />}
                <span className="truncate">{task.title}</span>
              </Link>
              {task.assignees.length > 0 && (
                <div className="hidden shrink-0 -space-x-1.5 sm:flex">
                  {task.assignees.slice(0, 3).map((a) => (
                    <span
                      key={a.id}
                      title={displayName(a)}
                      className="flex h-5 w-5 items-center justify-center rounded-full border border-white bg-gray-200 text-[9px] font-semibold text-gray-600 dark:border-gray-900 dark:bg-gray-700 dark:text-gray-300"
                    >
                      {initials(displayName(a))}
                    </span>
                  ))}
                </div>
              )}
              <div className="flex shrink-0 items-center gap-2">
                <Link
                  to={`/tasks/${task.id}`}
                  draggable={false}
                  className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                >
                  {t('taskList.details')}
                </Link>
                <button
                  type="button"
                  onClick={() => setConfirmDeleteId(task.id)}
                  title={t('common.delete')}
                  className="flex h-6 w-6 items-center justify-center rounded-full text-red-600 hover:bg-red-50 dark:text-red-400 dark:hover:bg-red-950/40"
                >
                  ×
                </button>
              </div>
            </div>
          ))}
        </div>
      ) : (
        <div className="space-y-2">{rows}</div>
      )}

      {confirmTask && (
        <ConfirmDialog
          title={t('taskList.deleteConfirmTitle')}
          message={t('taskList.deleteConfirmMessage', { title: confirmTask.title })}
          onCancel={() => setConfirmDeleteId(null)}
          onConfirm={() => {
            onDelete(confirmTask.id)
            setConfirmDeleteId(null)
          }}
        />
      )}
    </>
  )
}
