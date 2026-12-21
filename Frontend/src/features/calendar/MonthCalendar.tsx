import { useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { ChevronDown, ChevronRight, Folder, Repeat, GitBranch, type LucideIcon } from 'lucide-react'
import { useAuth } from '../../context/AuthContext'
import type { TaskItem } from '../tasks/types'
import { useTaskOrder } from '../tasks/useTaskOrder'
import { getMonthGrid, isSameDay, localDateKeyFromIso, parseDateOnly, toDateKey } from './dateUtils'

const WEEKDAY_KEYS = ['mon', 'tue', 'wed', 'thu', 'fri', 'sat', 'sun'] as const
const MONTH_KEYS = [
  'january', 'february', 'march', 'april', 'may', 'june',
  'july', 'august', 'september', 'october', 'november', 'december',
] as const
const MONTH_SHORT_KEYS = [
  'jan', 'feb', 'mar', 'apr', 'may', 'jun',
  'jul', 'aug', 'sep', 'oct', 'nov', 'dec',
] as const

const DOT_PALETTE = [
  '#ef4444', '#f97316', '#f59e0b', '#84cc16', '#22c55e', '#14b8a6',
  '#06b6d4', '#3b82f6', '#6366f1', '#a855f7', '#ec4899', '#78716c',
]

type SectionKey = 'main' | 'daily' | 'sub'

const SECTION_LABEL_KEYS: Record<SectionKey, string> = {
  main: 'calendar.sections.main',
  daily: 'calendar.sections.daily',
  sub: 'calendar.sections.sub',
}

const SECTION_ICONS: Record<SectionKey, LucideIcon> = {
  main: Folder,
  daily: Repeat,
  sub: GitBranch,
}

const SECTION_COLORS: Record<SectionKey, string> = {
  main: '#3b82f6',
  daily: '#f59e0b',
  sub: '#8b5cf6',
}

const DEFAULT_SECTION_ORDER: SectionKey[] = ['main', 'daily', 'sub']
const SECTION_ORDER_STORAGE_KEY = 'calendarSectionOrder'
const SECTION_COLLAPSED_STORAGE_KEY = 'calendarSectionCollapsed'

function loadCollapsedSections(): Set<SectionKey> {
  try {
    const stored = localStorage.getItem(SECTION_COLLAPSED_STORAGE_KEY)
    const parsed = stored ? (JSON.parse(stored) as SectionKey[]) : null
    if (parsed) {
      return new Set(parsed.filter((key): key is SectionKey => DEFAULT_SECTION_ORDER.includes(key)))
    }
  } catch {
    // fall through to default
  }
  return new Set()
}

// Same start/end resolution the day grid uses (routine tasks fall back to their creation
// date), exposed separately so the sidebar dot can jump the view to either endpoint.
function getTaskDateRange(task: TaskItem): { start: string; end: string | null } {
  const fallbackDateOnly = task.startDate ?? task.endDate ?? localDateKeyFromIso(task.createdAt)
  const start = task.startDate ?? fallbackDateOnly
  const end = task.endDate ?? fallbackDateOnly
  return { start, end: end !== start ? end : null }
}

function loadSectionOrder(): SectionKey[] {
  try {
    const stored = localStorage.getItem(SECTION_ORDER_STORAGE_KEY)
    const parsed = stored ? (JSON.parse(stored) as SectionKey[]) : null
    if (parsed && DEFAULT_SECTION_ORDER.every((key) => parsed.includes(key))) {
      return parsed
    }
  } catch {
    // fall through to default
  }
  return DEFAULT_SECTION_ORDER
}

interface Props {
  tasks: TaskItem[]
}

export default function MonthCalendar({ tasks }: Props) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { userId } = useAuth()
  const today = useMemo(() => new Date(), [])
  const [viewDate, setViewDate] = useState(() => new Date(today.getFullYear(), today.getMonth(), 1))

  const year = viewDate.getFullYear()
  const month = viewDate.getMonth()
  const grid = useMemo(() => getMonthGrid(year, month), [year, month])

  const [hiddenTaskIds, setHiddenTaskIds] = useState<Set<number>>(new Set())
  const [sectionOrder, setSectionOrder] = useState<SectionKey[]>(() => loadSectionOrder())
  const [collapsedSections, setCollapsedSections] = useState<Set<SectionKey>>(() => loadCollapsedSections())
  const draggedSection = useRef<SectionKey | null>(null)
  // Tracks, per task, whether the dot's last click landed on the end date — so the next
  // click alternates back to the start date instead of repeating the same jump.
  const dotShowingEnd = useRef<Map<number, boolean>>(new Map())

  const [showMonthPicker, setShowMonthPicker] = useState(false)
  const [pickerYear, setPickerYear] = useState(() => today.getFullYear())
  const monthPickerRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!showMonthPicker) return
    function handleClickOutside(e: MouseEvent) {
      if (monthPickerRef.current && !monthPickerRef.current.contains(e.target as Node)) {
        setShowMonthPicker(false)
      }
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [showMonthPicker])

  function handleSectionDrop(targetKey: SectionKey) {
    const draggedKey = draggedSection.current
    draggedSection.current = null
    if (!draggedKey || draggedKey === targetKey) return

    const next = [...sectionOrder]
    next.splice(next.indexOf(draggedKey), 1)
    next.splice(next.indexOf(targetKey), 0, draggedKey)

    setSectionOrder(next)
    localStorage.setItem(SECTION_ORDER_STORAGE_KEY, JSON.stringify(next))
  }

  function handleDotClick(task: TaskItem) {
    const { start, end } = getTaskDateRange(task)
    const showEnd = end !== null && dotShowingEnd.current.get(task.id) !== true
    dotShowingEnd.current.set(task.id, showEnd)

    const date = parseDateOnly(showEnd ? end! : start)
    setViewDate(new Date(date.getFullYear(), date.getMonth(), 1))
  }

  function toggleSectionCollapsed(key: SectionKey) {
    setCollapsedSections((prev) => {
      const next = new Set(prev)
      if (next.has(key)) {
        next.delete(key)
      } else {
        next.add(key)
      }
      localStorage.setItem(SECTION_COLLAPSED_STORAGE_KEY, JSON.stringify([...next]))
      return next
    })
  }

  function openMonthPicker() {
    setPickerYear(year)
    setShowMonthPicker(true)
  }

  function pickMonth(monthIndex: number) {
    setViewDate(new Date(pickerYear, monthIndex, 1))
    setShowMonthPicker(false)
  }

  function toggleTaskVisibility(id: number) {
    setHiddenTaskIds((prev) => {
      const next = new Set(prev)
      if (next.has(id)) {
        next.delete(id)
      } else {
        next.add(id)
      }
      return next
    })
  }

  const tasksWithDates = useMemo(
    () => tasks.filter((t) => t.startDate || t.endDate || t.isRoutine).slice().sort((a, b) => a.id - b.id),
    [tasks],
  )

  const dailyTasks = useMemo(() => tasksWithDates.filter((t) => t.isRoutine), [tasksWithDates])
  const mainTasks = useMemo(
    () => tasksWithDates.filter((t) => !t.isRoutine && t.parentTaskId === null),
    [tasksWithDates],
  )
  const subTasks = useMemo(
    () => tasksWithDates.filter((t) => !t.isRoutine && t.parentTaskId !== null),
    [tasksWithDates],
  )

  const { orderedTasks: orderedMainTasks, reorder: reorderMain } = useTaskOrder('calendarOrder:main', userId, mainTasks)
  const { orderedTasks: orderedDailyTasks, reorder: reorderDaily } = useTaskOrder('calendarOrder:daily', userId, dailyTasks)
  const { orderedTasks: orderedSubTasks, reorder: reorderSub } = useTaskOrder('calendarOrder:sub', userId, subTasks)

  const colorByTaskId = useMemo(() => {
    const map = new Map<number, string>()
    tasksWithDates.forEach((task, index) => {
      map.set(task.id, DOT_PALETTE[index % DOT_PALETTE.length])
    })
    return map
  }, [tasksWithDates])

  const tasksByDay = useMemo(() => {
    const map = new Map<string, TaskItem[]>()
    for (const task of tasksWithDates) {
      if (hiddenTaskIds.has(task.id)) continue
      const fallbackDateOnly = task.startDate ?? task.endDate ?? localDateKeyFromIso(task.createdAt)
      let start = parseDateOnly(task.startDate ?? fallbackDateOnly)
      let end = parseDateOnly(task.endDate ?? fallbackDateOnly)
      if (start > end) {
        ;[start, end] = [end, start]
      }

      const markers = isSameDay(start, end) ? [start] : [start, end]
      for (const day of markers) {
        const key = toDateKey(day)
        const list = map.get(key)
        if (list) {
          list.push(task)
        } else {
          map.set(key, [task])
        }
      }
    }
    return map
  }, [tasksWithDates, hiddenTaskIds])

  function goToPrevMonth() {
    setViewDate((prev) => new Date(prev.getFullYear(), prev.getMonth() - 1, 1))
  }

  function goToNextMonth() {
    setViewDate((prev) => new Date(prev.getFullYear(), prev.getMonth() + 1, 1))
  }

  function goToToday() {
    setViewDate(new Date(today.getFullYear(), today.getMonth(), 1))
  }

  return (
    <div className="flex gap-4 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
      <div className="min-w-0 flex-1">
        <div className="mb-3 flex items-center justify-between">
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={goToPrevMonth}
              className="rounded-md border border-gray-300 px-2 py-1 text-sm text-gray-600 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
            >
              ‹
            </button>
            <div className="relative" ref={monthPickerRef}>
              <button
                type="button"
                onClick={() => (showMonthPicker ? setShowMonthPicker(false) : openMonthPicker())}
                className="w-36 rounded-md px-2 py-1 text-center text-sm font-semibold text-gray-900 hover:bg-gray-100 dark:text-gray-100 dark:hover:bg-gray-800"
              >
                {t(`calendar.months.${MONTH_KEYS[month]}`)} {year}
              </button>

              {showMonthPicker && (
                <div className="absolute left-1/2 top-full z-20 mt-1 w-64 -translate-x-1/2 rounded-lg border border-gray-200 bg-white p-3 shadow-lg dark:border-gray-700 dark:bg-gray-800">
                  <div className="mb-2 flex items-center justify-between">
                    <button
                      type="button"
                      onClick={() => setPickerYear((y) => y - 1)}
                      className="rounded-md border border-gray-300 px-2 py-1 text-sm text-gray-600 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                    >
                      ‹
                    </button>
                    <span className="text-sm font-semibold text-gray-900 dark:text-gray-100">{pickerYear}</span>
                    <button
                      type="button"
                      onClick={() => setPickerYear((y) => y + 1)}
                      className="rounded-md border border-gray-300 px-2 py-1 text-sm text-gray-600 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                    >
                      ›
                    </button>
                  </div>
                  <div className="grid grid-cols-3 gap-1.5">
                    {MONTH_KEYS.map((monthKey, index) => {
                      const isSelected = pickerYear === year && index === month
                      return (
                        <button
                          key={monthKey}
                          type="button"
                          onClick={() => pickMonth(index)}
                          className={`rounded-md px-2 py-1.5 text-xs font-medium ${
                            isSelected
                              ? 'bg-[var(--accent-600)] text-white'
                              : 'text-gray-700 hover:bg-gray-100 dark:text-gray-300 dark:hover:bg-gray-700'
                          }`}
                        >
                          {t(`calendar.monthsShort.${MONTH_SHORT_KEYS[index]}`)}
                        </button>
                      )
                    })}
                  </div>
                </div>
              )}
            </div>
            <button
              type="button"
              onClick={goToNextMonth}
              className="rounded-md border border-gray-300 px-2 py-1 text-sm text-gray-600 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
            >
              ›
            </button>
          </div>
          <button
            type="button"
            onClick={goToToday}
            className="rounded-md border border-gray-300 px-3 py-1 text-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
          >
            {t('calendar.today')}
          </button>
        </div>

        <div className="grid grid-cols-7 gap-px overflow-hidden rounded-md border border-gray-200 bg-gray-200 text-xs dark:border-gray-800 dark:bg-gray-800">
          {WEEKDAY_KEYS.map((weekdayKey, i) => (
            <div
              key={weekdayKey}
              className={`px-2 py-1 text-center font-medium ${
                i >= 5
                  ? 'bg-orange-50 text-orange-600 dark:bg-orange-950/30 dark:text-orange-400'
                  : 'bg-gray-50 text-gray-500 dark:bg-gray-900 dark:text-gray-400'
              }`}
            >
              {t(`calendar.weekdays.${weekdayKey}`)}
            </div>
          ))}

          {grid.map((day, i) => {
            const inCurrentMonth = day.getMonth() === month
            const dayTasks = tasksByDay.get(toDateKey(day)) ?? []
            const isToday = isSameDay(day, today)
            const isWeekend = i % 7 >= 5
            return (
              <div
                key={toDateKey(day)}
                className={`min-h-20 p-1 ${
                  isToday
                    ? 'bg-[var(--accent-600)]/10 dark:bg-[var(--accent-500)]/20'
                    : !inCurrentMonth
                      ? 'bg-gray-50 text-gray-300 dark:bg-gray-950 dark:text-gray-700'
                      : isWeekend
                        ? 'bg-orange-50/50 dark:bg-orange-950/10'
                        : 'bg-white dark:bg-gray-900'
                }`}
              >
                <div
                  className={`mb-1 inline-flex h-5 w-5 items-center justify-center rounded-full text-[11px] ${
                    isToday
                      ? 'bg-[var(--accent-600)] font-semibold text-white'
                      : 'text-gray-500 dark:text-gray-400'
                  }`}
                >
                  {day.getDate()}
                </div>
                <div className="flex flex-wrap gap-1 px-0.5">
                  {dayTasks.map((task) => (
                    <button
                      key={task.id}
                      type="button"
                      onClick={() => navigate(`/tasks/${task.id}`)}
                      title={task.title}
                      style={{ backgroundColor: colorByTaskId.get(task.id) }}
                      className="h-2.5 w-2.5 shrink-0 rounded-full transition-transform hover:scale-125"
                    />
                  ))}
                </div>
              </div>
            )
          })}
        </div>
      </div>

      <div className="w-52 shrink-0 space-y-3 border-l border-gray-200 pl-3 dark:border-gray-800">
        {sectionOrder.map((key) => {
          const { tasks: sectionTasks, reorder, emptyLabel } =
            key === 'main'
              ? { tasks: orderedMainTasks, reorder: reorderMain, emptyLabel: 'calendar.empty.main' }
              : key === 'daily'
                ? { tasks: orderedDailyTasks, reorder: reorderDaily, emptyLabel: 'calendar.empty.daily' }
                : { tasks: orderedSubTasks, reorder: reorderSub, emptyLabel: 'calendar.empty.sub' }
          const SectionIcon = SECTION_ICONS[key]
          const isCollapsed = collapsedSections.has(key)
          return (
            <div
              key={key}
              draggable
              onDragStart={() => {
                draggedSection.current = key
              }}
              onDragOver={(e) => e.preventDefault()}
              onDrop={() => handleSectionDrop(key)}
              className="rounded-lg border border-gray-100 p-2 dark:border-gray-800"
            >
              <button
                type="button"
                onClick={() => toggleSectionCollapsed(key)}
                className="mb-0.5 flex w-full items-center gap-1.5 rounded px-0.5 py-0.5 text-xs font-semibold text-gray-700 hover:bg-gray-50 dark:text-gray-300 dark:hover:bg-gray-800/60"
              >
                <span
                  className="flex h-5 w-5 shrink-0 items-center justify-center rounded text-white"
                  style={{ backgroundColor: SECTION_COLORS[key] }}
                >
                  <SectionIcon size={11} strokeWidth={2.5} />
                </span>
                <span className="flex-1 text-left">{t(SECTION_LABEL_KEYS[key])}</span>
                <span className="shrink-0 text-[11px] font-normal text-gray-400 dark:text-gray-500">
                  {sectionTasks.length}
                </span>
                {isCollapsed ? (
                  <ChevronRight size={12} strokeWidth={2.5} className="shrink-0 text-gray-400" />
                ) : (
                  <ChevronDown size={12} strokeWidth={2.5} className="shrink-0 text-gray-400" />
                )}
              </button>
              {!isCollapsed &&
                (sectionTasks.length === 0 ? (
                  <p className="mt-1.5 text-xs text-gray-400 dark:text-gray-500">{t(emptyLabel)}</p>
                ) : (
                  <div className="mt-1.5">
                    <TaskToggleList
                      tasks={sectionTasks}
                      hiddenTaskIds={hiddenTaskIds}
                      colorByTaskId={colorByTaskId}
                      onToggle={toggleTaskVisibility}
                      onOpen={(id) => navigate(`/tasks/${id}`)}
                      onDotClick={handleDotClick}
                      onReorder={reorder}
                    />
                  </div>
                ))}
            </div>
          )
        })}
      </div>
    </div>
  )
}

interface TaskToggleListProps {
  tasks: TaskItem[]
  hiddenTaskIds: Set<number>
  colorByTaskId: Map<number, string>
  onToggle: (id: number) => void
  onOpen: (id: number) => void
  onDotClick: (task: TaskItem) => void
  onReorder: (draggedId: number, targetId: number) => void
}

function TaskToggleList({ tasks, hiddenTaskIds, colorByTaskId, onToggle, onOpen, onDotClick, onReorder }: TaskToggleListProps) {
  const { t } = useTranslation()
  const draggedTaskId = useRef<number | null>(null)

  return (
    <ul className="space-y-1.5">
      {tasks.map((task) => (
        <li
          key={task.id}
          draggable
          onDragStart={(e) => {
            e.stopPropagation()
            draggedTaskId.current = task.id
          }}
          onDragOver={(e) => {
            e.preventDefault()
            e.stopPropagation()
          }}
          onDrop={(e) => {
            e.stopPropagation()
            const draggedId = draggedTaskId.current
            draggedTaskId.current = null
            if (draggedId !== null) onReorder(draggedId, task.id)
          }}
          className="flex items-center gap-2 rounded px-1 py-0.5 hover:bg-gray-50 dark:hover:bg-gray-800/60"
        >
          <input
            type="checkbox"
            checked={!hiddenTaskIds.has(task.id)}
            onChange={() => onToggle(task.id)}
            className="h-3.5 w-3.5 shrink-0 rounded border-gray-300 dark:border-gray-600"
          />
          <button
            type="button"
            onClick={() => onDotClick(task)}
            title={t('calendar.goToDateTitle')}
            style={{ backgroundColor: colorByTaskId.get(task.id) }}
            className="h-2.5 w-2.5 shrink-0 rounded-full transition-transform hover:scale-125"
          />
          <button
            type="button"
            onClick={() => onOpen(task.id)}
            title={task.title}
            className="min-w-0 flex-1 truncate text-left text-xs text-gray-700 hover:underline dark:text-gray-300"
          >
            {task.title}
          </button>
        </li>
      ))}
    </ul>
  )
}
