import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Tag, CheckCircle2, AlertCircle, ChevronRight, ChevronDown } from 'lucide-react'
import { useDateFormat } from '../context/DateFormatContext'
import { useTheme } from '../context/ThemeContext'
import { paletteSwatch } from '../lib/colorAdapt'
import * as tagsApi from '../features/tags/tagsApi'
import type { TagReportItem } from '../features/tags/types'
import TaskReportModal from '../features/taskReports/TaskReportModal'
import * as taskReportsApi from '../features/taskReports/taskReportsApi'
import type { TaskReportDetail, TaskReportSummary } from '../features/taskReports/types'
import { dateLocale } from '../lib/dateLocale'

export default function ReportsPage() {
  const { t } = useTranslation()
  const { timeFormat } = useDateFormat()
  const { mode } = useTheme()
  const isDark = mode === 'dark'
  const [items, setItems] = useState<TagReportItem[]>([])
  const [loading, setLoading] = useState(true)
  const [tagsOpen, setTagsOpen] = useState(false)
  const [expandedId, setExpandedId] = useState<number | null>(null)
  const [history, setHistory] = useState<TaskReportSummary[]>([])
  const [historyLoading, setHistoryLoading] = useState(true)
  const [openReport, setOpenReport] = useState<TaskReportDetail | null>(null)

  useEffect(() => {
    tagsApi.getTagReport().then(({ data }) => setItems(data)).finally(() => setLoading(false))
    taskReportsApi.getReportHistory().then(({ data }) => setHistory(data)).finally(() => setHistoryLoading(false))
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

  async function handleOpenHistoryReport(id: number) {
    const { data } = await taskReportsApi.getReport(id)
    setOpenReport(data)
  }

  const usedTags = items.filter((i) => i.totalCount > 0).length
  const missingTags = items.filter((i) => i.totalCount === 0).length

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-4">
        <div>
          <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('reports.title')}</h1>
        </div>

        <div className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm dark:border-gray-800 dark:bg-gray-900">
          <button
            type="button"
            onClick={() => setTagsOpen((prev) => !prev)}
            className="flex w-full items-center justify-between gap-3 p-4 text-left hover:bg-gray-50 dark:hover:bg-gray-800/60"
          >
            <div className="min-w-0">
              <span className="flex items-center gap-2 text-sm font-semibold text-gray-900 dark:text-gray-100">
                {t('reports.tags')}
                {!loading && items.length > 0 && (
                  <span className="rounded-full bg-gray-100 px-2 py-0.5 text-xs font-semibold text-gray-600 dark:bg-gray-800 dark:text-gray-300">
                    {items.length}
                  </span>
                )}
              </span>
              <p className="mt-0.5 text-xs text-gray-500 dark:text-gray-400">
                {t('reports.tagsDescription')}
              </p>
            </div>
            {tagsOpen ? (
              <ChevronDown size={16} strokeWidth={2} className="shrink-0 text-gray-400" />
            ) : (
              <ChevronRight size={16} strokeWidth={2} className="shrink-0 text-gray-400" />
            )}
          </button>

          {tagsOpen && (
            <div className="space-y-4 border-t border-gray-100 p-4 dark:border-gray-800">
              {!loading && items.length > 0 && (
                <div className="grid grid-cols-3 gap-2">
                  <div className="flex items-center gap-3 rounded-xl border border-gray-200 bg-white p-3 shadow-sm dark:border-gray-800 dark:bg-gray-900">
                    <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-blue-500 text-white">
                      <Tag size={16} strokeWidth={2} />
                    </span>
                    <div className="min-w-0">
                      <p className="text-lg font-semibold leading-tight text-gray-900 dark:text-gray-100">{items.length}</p>
                      <p className="truncate text-xs text-gray-500 dark:text-gray-400">{t('reports.totalTags')}</p>
                    </div>
                  </div>
                  <div className="flex items-center gap-3 rounded-xl border border-gray-200 bg-white p-3 shadow-sm dark:border-gray-800 dark:bg-gray-900">
                    <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-emerald-500 text-white">
                      <CheckCircle2 size={16} strokeWidth={2} />
                    </span>
                    <div className="min-w-0">
                      <p className="text-lg font-semibold leading-tight text-gray-900 dark:text-gray-100">{usedTags}</p>
                      <p className="truncate text-xs text-gray-500 dark:text-gray-400">{t('reports.used')}</p>
                    </div>
                  </div>
                  <div className="flex items-center gap-3 rounded-xl border border-gray-200 bg-white p-3 shadow-sm dark:border-gray-800 dark:bg-gray-900">
                    <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-amber-500 text-white">
                      <AlertCircle size={16} strokeWidth={2} />
                    </span>
                    <div className="min-w-0">
                      <p className="text-lg font-semibold leading-tight text-gray-900 dark:text-gray-100">{missingTags}</p>
                      <p className="truncate text-xs text-gray-500 dark:text-gray-400">{t('reports.unused')}</p>
                    </div>
                  </div>
                </div>
              )}

              {loading ? (
                <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
              ) : items.length === 0 ? (
                <p className="rounded-xl border border-dashed border-gray-300 p-8 text-center text-sm text-gray-500 dark:border-gray-700 dark:text-gray-400">
                  {t('reports.noTags')}
                </p>
              ) : (
                <ul className="divide-y divide-gray-100 overflow-hidden rounded-xl border border-gray-200 dark:divide-gray-800 dark:border-gray-800">
                  {items.map((item) => {
                    const isExpanded = expandedId === item.tagId
                    return (
                      <li key={item.tagId} className="p-4">
                        <button
                          type="button"
                          onClick={() => item.byTask.length > 0 && setExpandedId(isExpanded ? null : item.tagId)}
                          disabled={item.byTask.length === 0}
                          className="flex w-full items-center gap-3 text-left disabled:cursor-default"
                        >
                          <span
                            className="inline-flex shrink-0 items-center rounded-full px-2 py-0.5 text-xs font-medium text-gray-800"
                            style={paletteSwatch(item.color ?? '#e5e7eb', isDark)}
                          >
                            {item.tagName}
                          </span>
                          <span className="flex-1 truncate text-sm text-gray-500 dark:text-gray-400">
                            {item.totalCount === 0
                              ? t('reports.tagNeverUsed')
                              : t('reports.tagUsedInTasks', { count: item.byTask.length })}
                          </span>
                          <span className="shrink-0 rounded-full bg-gray-100 px-2 py-0.5 text-xs font-semibold text-gray-700 dark:bg-gray-800 dark:text-gray-300">
                            {item.totalCount}
                          </span>
                          {item.byTask.length > 0 &&
                            (isExpanded ? (
                              <ChevronDown size={14} strokeWidth={2} className="shrink-0 text-gray-400" />
                            ) : (
                              <ChevronRight size={14} strokeWidth={2} className="shrink-0 text-gray-400" />
                            ))}
                        </button>

                        {isExpanded && (
                          <ul className="mt-3 space-y-1 border-t border-gray-100 pt-3 dark:border-gray-800">
                            {item.byTask.map((b) => (
                              <li key={b.taskId} className="flex items-center justify-between gap-2 text-xs">
                                <Link
                                  to={`/tasks/${b.taskId}`}
                                  className="truncate text-gray-700 hover:underline dark:text-gray-300"
                                >
                                  {b.taskTitle}
                                </Link>
                                <span className="shrink-0 text-gray-400 dark:text-gray-500">{b.count}</span>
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
          )}
        </div>

        <div className="pt-4">
          <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">{t('reports.historyTitle')}</h2>
          <p className="text-xs text-gray-500 dark:text-gray-400">
            {t('reports.historyDescription')}
          </p>
        </div>

        {historyLoading ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
        ) : history.length === 0 ? (
          <p className="rounded-xl border border-dashed border-gray-300 p-8 text-center text-sm text-gray-500 dark:border-gray-700 dark:text-gray-400">
            {t('reports.noReports')}
          </p>
        ) : (
          <ul className="divide-y divide-gray-100 overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm dark:divide-gray-800 dark:border-gray-800 dark:bg-gray-900">
            {history.map((r) => (
              <li key={r.id}>
                <button
                  type="button"
                  onClick={() => handleOpenHistoryReport(r.id)}
                  className="flex w-full items-center justify-between gap-3 p-4 text-left hover:bg-gray-50 dark:hover:bg-gray-800/60"
                >
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium text-gray-900 dark:text-gray-100">{r.taskTitle}</p>
                    <p className="text-xs text-gray-500 dark:text-gray-400">
                      {formatDateTime(r.generatedAt)} · {r.generatedByName}
                    </p>
                  </div>
                  <span
                    className={`shrink-0 rounded-full px-2 py-0.5 text-xs font-medium ${
                      r.isRoutine
                        ? 'bg-amber-100 text-amber-700 dark:bg-amber-950/40 dark:text-amber-400'
                        : 'bg-blue-100 text-blue-700 dark:bg-blue-950/40 dark:text-blue-400'
                    }`}
                  >
                    {r.isRoutine ? t('reports.routine') : t('reports.project')}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>

      {openReport && <TaskReportModal report={openReport} onClose={() => setOpenReport(null)} />}
    </div>
  )
}
