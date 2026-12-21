import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { createPortal } from 'react-dom'
import { BookOpen, X } from 'lucide-react'
import { useDateFormat } from '../../context/DateFormatContext'
import { deriveTaskSection, scrollToTaskSection } from '../../lib/taskSection'
import ActivityEntryList from './ActivityEntryList'
import * as activityLogApi from './activityLogApi'
import type { ActivityLogEntry } from './types'
import { dateLocale } from '../../lib/dateLocale'

const PAGE_SIZE = 20

interface Props {
  taskId: number
}

// Trigger button lives in the page header; the log itself opens as a right-side drawer
// that overlays the page (fixed + portal) instead of pushing task content around.
export default function TaskActivityLog({ taskId }: Props) {
  const { t } = useTranslation()
  const { timeFormat } = useDateFormat()
  const [mounted, setMounted] = useState(false)
  const [visible, setVisible] = useState(false)
  const [entries, setEntries] = useState<ActivityLogEntry[]>([])
  const [totalCount, setTotalCount] = useState(0)
  const [loading, setLoading] = useState(false)
  const [loadingMore, setLoadingMore] = useState(false)

  useEffect(() => {
    if (!mounted) return
    function handleKeyDown(e: KeyboardEvent) {
      if (e.key === 'Escape') close()
    }
    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [mounted])

  // Fetched fresh every time the drawer opens (not once on page load), so a change made
  // earlier in the same visit — table edit, status change, etc. — always shows up here
  // without needing a full page reload.
  function open() {
    setMounted(true)
    setLoading(true)
    requestAnimationFrame(() => setVisible(true))
    activityLogApi
      .getActivityLog({ taskId, skip: 0, take: PAGE_SIZE })
      .then(({ data }) => {
        setEntries(data.items)
        setTotalCount(data.totalCount)
      })
      .finally(() => setLoading(false))
  }

  function close() {
    setVisible(false)
    setTimeout(() => setMounted(false), 200)
  }

  function loadMore() {
    setLoadingMore(true)
    activityLogApi
      .getActivityLog({ taskId, skip: entries.length, take: PAGE_SIZE })
      .then(({ data }) => {
        setEntries((prev) => [...prev, ...data.items])
        setTotalCount(data.totalCount)
      })
      .finally(() => setLoadingMore(false))
  }

  function formatTime(value: string) {
    return new Date(value).toLocaleString(dateLocale(), {
      hour: '2-digit',
      minute: '2-digit',
      hour12: timeFormat === '12',
    })
  }

  function dateLabel(value: string) {
    return new Date(value).toLocaleDateString(dateLocale(), { day: '2-digit', month: 'long', year: 'numeric' })
  }

  // Already on the right task here, so "go to the change" means scrolling this same
  // page to the section it happened in, once the drawer's own close animation clears.
  function handleEntryClick(entry: ActivityLogEntry) {
    close()
    const section = deriveTaskSection(entry.message)
    if (section) {
      setTimeout(() => scrollToTaskSection(section), 220)
    }
  }

  return (
    <>
      <button
        type="button"
        onClick={open}
        className="inline-flex items-center gap-1.5 rounded-md border border-gray-300 px-3 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
      >
        <BookOpen size={15} strokeWidth={2} />
        {t('activityLog.title')}
      </button>

      {mounted &&
        createPortal(
          <div
            className={`fixed inset-0 z-50 flex justify-end bg-black/40 transition-opacity duration-200 ${
              visible ? 'opacity-100' : 'opacity-0'
            }`}
            onClick={close}
          >
            <div
              className={`flex h-full w-full max-w-md flex-col bg-white shadow-xl transition-transform duration-200 ease-out dark:bg-gray-900 ${
                visible ? 'translate-x-0' : 'translate-x-full'
              }`}
              onClick={(e) => e.stopPropagation()}
            >
              <div className="flex shrink-0 items-center justify-between border-b border-gray-200 p-4 dark:border-gray-800">
                <span className="flex items-center gap-2">
                  <BookOpen size={16} strokeWidth={2} className="text-gray-400 dark:text-gray-500" />
                  <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">{t('activityLog.title')}</h2>
                </span>
                <button
                  type="button"
                  onClick={close}
                  className="rounded-md p-1 text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:hover:bg-gray-800 dark:hover:text-gray-200"
                >
                  <X size={18} strokeWidth={2} />
                </button>
              </div>

              <div className="flex-1 space-y-4 overflow-y-auto p-4">
                {loading ? (
                  <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
                ) : entries.length === 0 ? (
                  <p className="text-sm text-gray-400 dark:text-gray-500">{t('activityLog.empty')}</p>
                ) : (
                  <>
                    <ActivityEntryList
                      entries={entries}
                      formatTime={formatTime}
                      dateLabel={dateLabel}
                      onEntryClick={handleEntryClick}
                      showUserName
                    />

                    {entries.length < totalCount && (
                      <div className="flex justify-center pt-1">
                        <button
                          type="button"
                          onClick={loadMore}
                          disabled={loadingMore}
                          className="rounded-md border border-gray-300 px-4 py-1.5 text-xs font-medium text-gray-700 hover:bg-gray-100 disabled:cursor-not-allowed disabled:text-gray-400 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                        >
                          {loadingMore ? t('common.loading') : t('activityLog.loadMore')}
                        </button>
                      </div>
                    )}
                  </>
                )}
              </div>
            </div>
          </div>,
          document.body,
        )}
    </>
  )
}
