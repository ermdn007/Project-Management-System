import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ArrowLeft, Activity, CalendarRange, Search } from 'lucide-react'
import DateField from '../components/DateField'
import { useDateFormat } from '../context/DateFormatContext'
import ActivityEntryList from '../features/activityLog/ActivityEntryList'
import * as activityLogApi from '../features/activityLog/activityLogApi'
import type { ActivityLogEntry } from '../features/activityLog/types'
import * as usersApi from '../features/users/usersApi'
import type { UserPermission } from '../features/tasks/types'
import { displayName, initials } from '../lib/userDisplay'
import { ROLE_LABELS } from '../lib/roleLabels'
import { deriveTaskSection } from '../lib/taskSection'
import { dateLocale } from '../lib/dateLocale'

const PAGE_SIZE = 50

export default function EmployeeActivityPage() {
  const { t } = useTranslation()
  const { userId } = useParams<{ userId: string }>()
  const numericUserId = Number(userId)
  const { timeFormat } = useDateFormat()
  const navigate = useNavigate()

  const [employee, setEmployee] = useState<UserPermission | null>(null)
  const [employeeLoading, setEmployeeLoading] = useState(true)
  const [entries, setEntries] = useState<ActivityLogEntry[]>([])
  const [totalCount, setTotalCount] = useState(0)
  const [loading, setLoading] = useState(true)
  const [loadingMore, setLoadingMore] = useState(false)

  const [dateFrom, setDateFrom] = useState<string | null>(null)
  const [dateTo, setDateTo] = useState<string | null>(null)
  const [draftDateFrom, setDraftDateFrom] = useState<string | null>(null)
  const [draftDateTo, setDraftDateTo] = useState<string | null>(null)
  const [showDateFilter, setShowDateFilter] = useState(false)
  const hasDateFilter = dateFrom !== null || dateTo !== null

  const [search, setSearch] = useState('')
  const [debouncedSearch, setDebouncedSearch] = useState('')

  useEffect(() => {
    const timeout = setTimeout(() => setDebouncedSearch(search.trim()), 300)
    return () => clearTimeout(timeout)
  }, [search])

  useEffect(() => {
    usersApi
      .getUserPermissions()
      .then(({ data }) => setEmployee(data.find((u) => u.id === numericUserId) ?? null))
      .finally(() => setEmployeeLoading(false))
  }, [numericUserId])

  useEffect(() => {
    setLoading(true)
    activityLogApi
      .getActivityLog({
        userId: numericUserId,
        from: dateFrom,
        to: dateTo,
        search: debouncedSearch,
        skip: 0,
        take: PAGE_SIZE,
      })
      .then(({ data }) => {
        setEntries(data.items)
        setTotalCount(data.totalCount)
      })
      .finally(() => setLoading(false))
  }, [numericUserId, dateFrom, dateTo, debouncedSearch])

  function loadMore() {
    setLoadingMore(true)
    activityLogApi
      .getActivityLog({
        userId: numericUserId,
        from: dateFrom,
        to: dateTo,
        search: debouncedSearch,
        skip: entries.length,
        take: PAGE_SIZE,
      })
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

  function handleEntryClick(entry: ActivityLogEntry) {
    if (entry.taskItemId) {
      navigate(`/tasks/${entry.taskItemId}`, { state: { scrollTo: deriveTaskSection(entry.message) } })
    }
  }

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-4">
        <Link
          to="/activity"
          className="inline-flex items-center gap-1.5 text-sm text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
        >
          <ArrowLeft size={16} strokeWidth={2} />
          {t('activity.backToEmployees')}
        </Link>

        {employeeLoading ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
        ) : employee ? (
          <div className="flex items-center gap-3 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
            <span className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-teal-500 text-base font-semibold text-white">
              {initials(employee)}
            </span>
            <div className="min-w-0 flex-1">
              <p className="truncate text-base font-semibold text-gray-900 dark:text-gray-100">
                {displayName(employee)}
              </p>
              <p className="truncate text-sm text-gray-500 dark:text-gray-400">{employee.email}</p>
            </div>
            <span className="shrink-0 rounded-full bg-gray-100 px-2.5 py-1 text-xs font-medium text-gray-600 dark:bg-gray-800 dark:text-gray-300">
              {ROLE_LABELS[employee.role]}
            </span>
          </div>
        ) : (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('activity.employeeNotFound')}</p>
        )}

        <div className="relative">
          <Search size={15} strokeWidth={2} className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" />
          <input
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder={t('activity.entrySearchPlaceholder')}
            className="w-full rounded-md border border-gray-300 py-1.5 pl-9 pr-3 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
          />
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => (showDateFilter ? closeDateFilterWithoutApplying() : openDateFilter())}
            className={`inline-flex items-center gap-1.5 rounded-md border px-3 py-1.5 text-xs font-medium ${
              hasDateFilter
                ? 'border-[var(--accent-600)] bg-[var(--accent-600)] text-white'
                : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
            }`}
          >
            <CalendarRange size={14} strokeWidth={2} />
            {t('activity.dateSearch')}{hasDateFilter ? ' ✓' : ''}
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
                {t('activity.clear')}
              </button>
            )}
          </div>
        )}

        {loading ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
        ) : entries.length === 0 ? (
          <div className="flex flex-col items-center gap-3 rounded-xl border border-dashed border-gray-300 bg-white p-10 text-center dark:border-gray-700 dark:bg-gray-900">
            <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-teal-500 text-white">
              <Activity size={20} strokeWidth={2} />
            </span>
            <p className="text-sm text-gray-500 dark:text-gray-400">{t('activity.noMatchingEntries')}</p>
          </div>
        ) : (
          <div className="space-y-4">
            <ActivityEntryList
              entries={entries}
              formatTime={formatTime}
              dateLabel={dateLabel}
              onEntryClick={handleEntryClick}
              showTaskTitle
            />

            {entries.length < totalCount && (
              <div className="flex justify-center">
                <button
                  type="button"
                  onClick={loadMore}
                  disabled={loadingMore}
                  className="rounded-md border border-gray-300 px-4 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-100 disabled:cursor-not-allowed disabled:text-gray-400 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                >
                  {loadingMore ? t('common.loading') : t('activity.loadMore')}
                </button>
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  )
}
