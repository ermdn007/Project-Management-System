import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ClipboardList, NotepadText, Table2, StickyNote, MessageSquare, CalendarRange, type LucideIcon } from 'lucide-react'
import ConfirmDialog from '../components/ConfirmDialog'
import DateField from '../components/DateField'
import { useDateFormat } from '../context/DateFormatContext'
import * as trashApi from '../features/trash/trashApi'
import type { TrashItem, TrashItemType } from '../features/trash/types'
import { dateLocale } from '../lib/dateLocale'
import { translateServerMessage } from '../lib/serverMessages'

const TYPE_ICON: Record<TrashItemType, LucideIcon> = {
  Task: ClipboardList,
  RoutineWorkLog: NotepadText,
  CustomSubTable: Table2,
  CustomTable: Table2,
  TaskGeneralNote: StickyNote,
  TaskNote: MessageSquare,
}

const TYPE_COLOR: Record<TrashItemType, string> = {
  Task: '#3b82f6',
  RoutineWorkLog: '#f59e0b',
  CustomSubTable: '#8b5cf6',
  CustomTable: '#8b5cf6',
  TaskGeneralNote: '#10b981',
  TaskNote: '#f43f5e',
}

const FILTERS: { labelKey: string; types: TrashItemType[] | null }[] = [
  { labelKey: 'trash.filters.all', types: null },
  { labelKey: 'trash.filters.tasks', types: ['Task'] },
  { labelKey: 'trash.filters.workLog', types: ['RoutineWorkLog'] },
  { labelKey: 'trash.filters.notes', types: ['TaskGeneralNote', 'TaskNote'] },
  { labelKey: 'trash.filters.taskTables', types: ['CustomSubTable', 'CustomTable'] },
]

function groupLabelFor(item: TrashItem, t: (key: string) => string): string {
  if (item.type === 'Task') {
    return item.subtitleContext === 'Günlük görev' ? t('trash.groups.routineTasks') : t('trash.groups.projects')
  }
  if (item.type === 'RoutineWorkLog') return t('trash.groups.workLogs')
  if (item.type === 'TaskGeneralNote') return t('trash.groups.taskNotes')
  if (item.type === 'TaskNote') return t('trash.groups.workLogNotes')
  return t('trash.groups.taskTables')
}

// Custom table / sub-table titles arrive as the default Turkish names ("Özel Tablo",
// "Alt Tablo") when no custom name was set; other titles are user data and stay as is.
function displayTitle(item: TrashItem): string {
  return item.type === 'CustomTable' || item.type === 'CustomSubTable'
    ? translateServerMessage(item.title)
    : item.title
}

interface TrashCluster {
  key: string
  label: string
  items: TrashItem[]
}

// Items already arrive sorted by deletion time (most recent first). Consecutive items of
// the same type collapse into one cluster instead of every deletion getting its own row —
// two "İş Akışı" deletions with a "Görevler" deletion between them stay separate clusters,
// since that's what the chronological list actually looked like.
function buildClusters(items: TrashItem[], t: (key: string) => string): TrashCluster[] {
  const clusters: TrashCluster[] = []
  for (const item of items) {
    const label = groupLabelFor(item, t)
    const last = clusters[clusters.length - 1]
    if (last && last.label === label) {
      last.items.push(item)
    } else {
      clusters.push({ key: `${item.type}-${item.id}`, label, items: [item] })
    }
  }
  return clusters
}

interface ItemRowProps {
  item: TrashItem
  formatDateTime: (value: string) => string
  daysRemaining: (value: string) => number
  onRestore: (item: TrashItem) => void
  onPurgeRequest: (item: TrashItem) => void
}

function TrashItemRow({ item, formatDateTime, daysRemaining, onRestore, onPurgeRequest }: ItemRowProps) {
  const { t } = useTranslation()
  const Icon = TYPE_ICON[item.type]
  const [datePart, timePart] = formatDateTime(item.deletedAt).split(' ')
  return (
    <div className="flex gap-4 p-4">
      <div className="flex w-16 shrink-0 flex-col items-end pt-0.5 text-right">
        <span className="text-xs font-semibold text-gray-700 dark:text-gray-300">{datePart}</span>
        <span className="text-[11px] text-gray-400 dark:text-gray-500">{timePart}</span>
      </div>
      <div className="relative flex shrink-0 flex-col items-center">
        <span
          className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full text-white"
          style={{ backgroundColor: TYPE_COLOR[item.type] }}
        >
          <Icon size={13} strokeWidth={2} />
        </span>
      </div>
      <div className="min-w-0 flex-1 pt-0.5">
        <div className="flex items-start justify-between gap-3">
          <div className="min-w-0">
            <p className="truncate text-sm font-medium text-gray-900 dark:text-gray-100">{displayTitle(item)}</p>
            {item.subtitleContext && (
              <p className="truncate text-xs text-gray-500 dark:text-gray-400">{translateServerMessage(item.subtitleContext)}</p>
            )}
          </div>
          <span className="shrink-0 text-xs text-gray-400 dark:text-gray-500">{t('trash.daysLeft', { count: daysRemaining(item.expiresAt) })}</span>
        </div>
        <div className="mt-2 flex items-center gap-3">
          <button
            type="button"
            onClick={() => onRestore(item)}
            className="rounded-md bg-[var(--accent-600)] px-3 py-1 text-xs font-medium text-white hover:bg-[var(--accent-700)]"
          >
            {t('trash.restore')}
          </button>
          <button
            type="button"
            onClick={() => onPurgeRequest(item)}
            className="text-xs text-red-600 hover:underline dark:text-red-400"
          >
            {t('trash.purge')}
          </button>
        </div>
      </div>
    </div>
  )
}

export default function TrashPage() {
  const { t } = useTranslation()
  const { timeFormat } = useDateFormat()
  const [items, setItems] = useState<TrashItem[]>([])
  const [loading, setLoading] = useState(true)
  const [purgeTarget, setPurgeTarget] = useState<TrashItem | null>(null)
  const [confirmEmptyAll, setConfirmEmptyAll] = useState(false)
  const [search, setSearch] = useState('')
  const [filterIndex, setFilterIndex] = useState(0)
  const [dateFrom, setDateFrom] = useState<string | null>(null)
  const [dateTo, setDateTo] = useState<string | null>(null)
  const [draftDateFrom, setDraftDateFrom] = useState<string | null>(null)
  const [draftDateTo, setDraftDateTo] = useState<string | null>(null)
  const [showDateFilter, setShowDateFilter] = useState(false)
  const [expandedClusters, setExpandedClusters] = useState<Set<string>>(new Set())
  const hasDateFilter = dateFrom !== null || dateTo !== null

  // The panel edits a draft copy — Ara commits it to the applied filter, İptal (or toggling
  // the panel closed any other way) discards it and reverts to whatever's already applied.
  function openDateFilter() {
    setDraftDateFrom(dateFrom)
    setDraftDateTo(dateTo)
    setShowDateFilter(true)
  }

  function closeDateFilterWithoutApplying() {
    setDraftDateFrom(dateFrom)
    setDraftDateTo(dateTo)
    setShowDateFilter(false)
  }

  function applyDateFilter() {
    setDateFrom(draftDateFrom)
    setDateTo(draftDateTo)
    setShowDateFilter(false)
  }

  function clearDateFilter() {
    setDraftDateFrom(null)
    setDraftDateTo(null)
    setDateFrom(null)
    setDateTo(null)
  }

  function toggleCluster(key: string) {
    setExpandedClusters((prev) => {
      const next = new Set(prev)
      if (next.has(key)) {
        next.delete(key)
      } else {
        next.add(key)
      }
      return next
    })
  }

  function isWithinDateRange(deletedAt: string): boolean {
    const deletedAtMs = new Date(deletedAt).getTime()
    if (dateFrom && deletedAtMs < new Date(`${dateFrom}T00:00:00`).getTime()) return false
    if (dateTo && deletedAtMs > new Date(`${dateTo}T23:59:59.999`).getTime()) return false
    return true
  }

  const activeFilter = FILTERS[filterIndex]
  const filteredItems = items.filter((item) => {
    if (activeFilter.types && !activeFilter.types.includes(item.type)) return false
    if (!isWithinDateRange(item.deletedAt)) return false
    const term = search.trim().toLowerCase()
    if (!term) return true
    return (
      item.title.toLowerCase().includes(term) ||
      (item.subtitleContext ?? '').toLowerCase().includes(term)
    )
  })

  function loadAll() {
    return trashApi.getTrash().then(({ data }) => setItems(data))
  }

  useEffect(() => {
    loadAll().finally(() => setLoading(false))
  }, [])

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

  function daysRemaining(expiresAt: string) {
    const diffMs = new Date(expiresAt).getTime() - Date.now()
    return Math.max(0, Math.ceil(diffMs / (1000 * 60 * 60 * 24)))
  }

  async function handleRestore(item: TrashItem) {
    await trashApi.restoreItem(item.type, item.id)
    setItems((prev) => prev.filter((i) => !(i.type === item.type && i.id === item.id)))
  }

  async function handlePurge(item: TrashItem) {
    await trashApi.purgeItem(item.type, item.id)
    setItems((prev) => prev.filter((i) => !(i.type === item.type && i.id === item.id)))
    setPurgeTarget(null)
  }

  async function handleEmptyAll() {
    await trashApi.emptyTrash()
    setItems([])
    setConfirmEmptyAll(false)
  }

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-4">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('trash.title')}</h1>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              {t('trash.subtitle')}
            </p>
          </div>
          {items.length > 0 && (
            <button
              type="button"
              onClick={() => setConfirmEmptyAll(true)}
              className="shrink-0 rounded-md border border-red-300 px-3 py-1.5 text-sm font-medium text-red-600 hover:bg-red-50 dark:border-red-900 dark:text-red-400 dark:hover:bg-red-950/40"
            >
              {t('trash.emptyAll')}
            </button>
          )}
        </div>

        {confirmEmptyAll && (
          <ConfirmDialog
            title={t('trash.emptyConfirmTitle')}
            message={t('trash.emptyConfirmMessage')}
            confirmLabel={t('trash.emptyConfirmLabel')}
            onCancel={() => setConfirmEmptyAll(false)}
            onConfirm={handleEmptyAll}
          />
        )}

        {purgeTarget && (
          <ConfirmDialog
            title={t('trash.purgeTitle')}
            message={t('trash.purgeMessage', { title: displayTitle(purgeTarget) })}
            confirmLabel={t('trash.purge')}
            onCancel={() => setPurgeTarget(null)}
            onConfirm={() => handlePurge(purgeTarget)}
          />
        )}

        {!loading && items.length > 0 && (
          <div className="space-y-2">
            <input
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder={t('trash.searchPlaceholder')}
              className="w-full rounded-md border border-gray-300 px-3 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            />
            <div className="flex flex-wrap gap-2">
              {FILTERS.map((filter, index) => (
                <button
                  key={filter.labelKey}
                  type="button"
                  onClick={() => setFilterIndex(index)}
                  className={`rounded-md border px-3 py-1 text-xs font-medium ${
                    filterIndex === index
                      ? 'border-[var(--accent-600)] bg-[var(--accent-600)] text-white'
                      : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
                  }`}
                >
                  {t(filter.labelKey)}
                </button>
              ))}
              <button
                type="button"
                onClick={() => (showDateFilter ? closeDateFilterWithoutApplying() : openDateFilter())}
                className={`inline-flex items-center gap-1.5 rounded-md border px-3 py-1 text-xs font-medium ${
                  hasDateFilter
                    ? 'border-[var(--accent-600)] bg-[var(--accent-600)] text-white'
                    : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
                }`}
              >
                <CalendarRange size={14} strokeWidth={2} />
                {t('trash.dateSearch')}{hasDateFilter ? ' ✓' : ''}
              </button>
            </div>

            {showDateFilter && (
              <div
                className="flex flex-wrap items-center gap-2 rounded-md border border-gray-200 bg-gray-50 p-2 dark:border-gray-800 dark:bg-gray-800/40"
                onKeyDown={(e) => {
                  if (e.key === 'Enter') {
                    e.preventDefault()
                    applyDateFilter()
                  } else if (e.key === 'Escape') {
                    e.preventDefault()
                    closeDateFilterWithoutApplying()
                  }
                }}
              >
                <span className="text-xs font-medium text-gray-500 dark:text-gray-400">{t('trash.deletedDate')}</span>
                <DateField value={draftDateFrom} onChange={setDraftDateFrom} />
                <span className="text-gray-400 dark:text-gray-600">–</span>
                <DateField value={draftDateTo} onChange={setDraftDateTo} />
                <button
                  type="button"
                  onClick={applyDateFilter}
                  className="rounded-md bg-[var(--accent-600)] px-3 py-1 text-xs font-medium text-white hover:bg-[var(--accent-700)]"
                >
                  {t('common.search')}
                </button>
                <button
                  type="button"
                  onClick={closeDateFilterWithoutApplying}
                  className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                >
                  {t('common.cancel')}
                </button>
                {hasDateFilter && (
                  <button
                    type="button"
                    onClick={clearDateFilter}
                    className="text-xs text-gray-500 hover:underline dark:text-gray-400"
                  >
                    {t('trash.clear')}
                  </button>
                )}
              </div>
            )}
          </div>
        )}

        {loading ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
        ) : items.length === 0 ? (
          <p className="rounded-xl border border-dashed border-gray-300 p-8 text-center text-sm text-gray-500 dark:border-gray-700 dark:text-gray-400">
            {t('trash.empty')}
          </p>
        ) : filteredItems.length === 0 ? (
          <p className="rounded-xl border border-dashed border-gray-300 p-8 text-center text-sm text-gray-500 dark:border-gray-700 dark:text-gray-400">
            {t('trash.noMatches')}
          </p>
        ) : (
          <ul className="space-y-2">
            {buildClusters(filteredItems, t).map((cluster) => {
              if (cluster.items.length === 1) {
                return (
                  <li
                    key={cluster.key}
                    className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm dark:border-gray-800 dark:bg-gray-900"
                  >
                    <TrashItemRow
                      item={cluster.items[0]}
                      formatDateTime={formatDateTime}
                      daysRemaining={daysRemaining}
                      onRestore={handleRestore}
                      onPurgeRequest={setPurgeTarget}
                    />
                  </li>
                )
              }

              const isExpanded = expandedClusters.has(cluster.key)
              const latest = cluster.items[0]
              return (
                <li
                  key={cluster.key}
                  className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm dark:border-gray-800 dark:bg-gray-900"
                >
                  <button
                    type="button"
                    onClick={() => toggleCluster(cluster.key)}
                    className="flex w-full items-center gap-3 p-4 text-left hover:bg-gray-50 dark:hover:bg-gray-800/60"
                  >
                    {(() => {
                      const Icon = TYPE_ICON[latest.type]
                      return (
                        <span
                          className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full text-white"
                          style={{ backgroundColor: TYPE_COLOR[latest.type] }}
                        >
                          <Icon size={13} strokeWidth={2} />
                        </span>
                      )
                    })()}
                    <div className="min-w-0 flex-1">
                      <p className="truncate text-sm font-medium text-gray-900 dark:text-gray-100">
                        {cluster.label}{' '}
                        <span className="text-xs font-normal text-gray-400 dark:text-gray-500">({cluster.items.length})</span>
                      </p>
                      <p className="truncate text-xs text-gray-500 dark:text-gray-400">
                        {t('trash.lastDeleted', { date: formatDateTime(latest.deletedAt) })}
                      </p>
                    </div>
                    <span className="shrink-0 text-gray-400">{isExpanded ? '▾' : '▸'}</span>
                  </button>

                  {isExpanded && (
                    <ul className="divide-y divide-gray-100 border-t border-gray-100 dark:divide-gray-800 dark:border-gray-800">
                      {cluster.items.map((item) => (
                        <li key={`${item.type}-${item.id}`}>
                          <TrashItemRow
                            item={item}
                            formatDateTime={formatDateTime}
                            daysRemaining={daysRemaining}
                            onRestore={handleRestore}
                            onPurgeRequest={setPurgeTarget}
                          />
                        </li>
                      ))}
                    </ul>
                  )}
                </li>
              )
            })}
          </ul>
        )}
      </div>
    </div>
  )
}
