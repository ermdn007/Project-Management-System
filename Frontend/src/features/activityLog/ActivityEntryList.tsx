import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ChevronDown, ChevronRight } from 'lucide-react'
import { ACTIVITY_CATEGORY_STYLES } from './activityCategory'
import type { ActivityLogEntry } from './types'
import { translateServerMessage } from '../../lib/serverMessages'

interface DayGroup {
  key: string
  label: string
  entries: ActivityLogEntry[]
}

// Entries arrive newest-first; consecutive entries that fall on the same calendar day
// (in the viewer's local time) collapse under one date heading.
function groupByDay(entries: ActivityLogEntry[], dateLabel: (value: string) => string): DayGroup[] {
  const groups: DayGroup[] = []
  for (const entry of entries) {
    const label = dateLabel(entry.createdAt)
    const last = groups[groups.length - 1]
    if (last && last.label === label) {
      last.entries.push(entry)
    } else {
      groups.push({ key: `${label}-${entry.id}`, label, entries: [entry] })
    }
  }
  return groups
}

interface Cluster {
  key: string
  category: ActivityLogEntry['category']
  entries: ActivityLogEntry[]
}

// Within a day, consecutive entries of the same kind (all "değer değişikliği", all
// "silme", ...) collapse into one bubble instead of repeating the same icon over and
// over — expand it to see the individual entries.
function clusterByCategory(entries: ActivityLogEntry[]): Cluster[] {
  const clusters: Cluster[] = []
  for (const entry of entries) {
    const last = clusters[clusters.length - 1]
    if (last && last.category === entry.category) {
      last.entries.push(entry)
    } else {
      clusters.push({ key: `${entry.category}-${entry.id}`, category: entry.category, entries: [entry] })
    }
  }
  return clusters
}

interface Props {
  entries: ActivityLogEntry[]
  formatTime: (value: string) => string
  dateLabel: (value: string) => string
  onEntryClick?: (entry: ActivityLogEntry) => void
  showUserName?: boolean
  showTaskTitle?: boolean
}

export default function ActivityEntryList({
  entries,
  formatTime,
  dateLabel,
  onEntryClick,
  showUserName,
  showTaskTitle,
}: Props) {
  const { t } = useTranslation()
  const [expandedClusters, setExpandedClusters] = useState<Set<string>>(new Set())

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

  const groups = groupByDay(entries, dateLabel)

  return (
    <div className="space-y-4">
      {groups.map((group) => (
        <div key={group.key} className="space-y-2">
          <p className="text-xs font-semibold uppercase tracking-wide text-gray-400 dark:text-gray-500">
            {group.label}
          </p>
          <ul className="space-y-2">
            {clusterByCategory(group.entries).map((cluster) => {
              const { icon: Icon, color, label } = ACTIVITY_CATEGORY_STYLES[cluster.category]
              const latest = cluster.entries[0]
              const isMulti = cluster.entries.length > 1
              const isExpanded = expandedClusters.has(cluster.key)
              const clickable = isMulti || (Boolean(onEntryClick) && Boolean(latest.taskItemId))

              return (
                <li
                  key={cluster.key}
                  className="overflow-hidden rounded-lg border border-gray-200 bg-white shadow-sm dark:border-gray-800 dark:bg-gray-900"
                  style={{ borderLeft: `3px solid ${color}` }}
                >
                  <button
                    type="button"
                    disabled={!clickable}
                    onClick={() => (isMulti ? toggleCluster(cluster.key) : onEntryClick?.(latest))}
                    className={`flex w-full items-start gap-3 p-3 text-left ${
                      clickable ? 'hover:bg-gray-50 dark:hover:bg-gray-800/60' : 'cursor-default'
                    }`}
                  >
                    <span
                      className="flex h-7 w-7 shrink-0 items-center justify-center rounded-md"
                      style={{ backgroundColor: `${color}22`, color }}
                    >
                      <Icon size={14} strokeWidth={2} />
                    </span>
                    <div className="min-w-0 flex-1">
                      {isMulti ? (
                        <>
                          <p className="text-sm font-medium text-gray-900 dark:text-gray-100">
                            {label}{' '}
                            <span className="font-normal text-gray-400 dark:text-gray-500">
                              · {t('activityLog.entriesCount', { count: cluster.entries.length })}
                            </span>
                          </p>
                          <p className="mt-0.5 truncate text-xs text-gray-500 dark:text-gray-400">
                            {translateServerMessage(latest.message)}
                          </p>
                        </>
                      ) : (
                        <>
                          <p className="text-sm text-gray-900 dark:text-gray-100">
                            {showUserName && <span className="font-medium">{latest.userDisplayName} </span>}
                            {translateServerMessage(latest.message)}
                          </p>
                          {showTaskTitle && latest.taskTitle && (
                            <p className="mt-1 truncate text-[11px] uppercase tracking-wide text-gray-400 dark:text-gray-500">
                              {latest.taskTitle}
                            </p>
                          )}
                        </>
                      )}
                    </div>
                    <span className="shrink-0 text-xs text-gray-400 dark:text-gray-500">
                      {formatTime(latest.createdAt)}
                    </span>
                    {isMulti &&
                      (isExpanded ? (
                        <ChevronDown size={14} strokeWidth={2} className="mt-0.5 shrink-0 text-gray-400" />
                      ) : (
                        <ChevronRight size={14} strokeWidth={2} className="mt-0.5 shrink-0 text-gray-400" />
                      ))}
                  </button>

                  {isMulti && isExpanded && (
                    <ul className="divide-y divide-gray-100 border-t border-gray-100 dark:divide-gray-800 dark:border-gray-800">
                      {cluster.entries.map((entry) => {
                        const entryClickable = Boolean(onEntryClick) && Boolean(entry.taskItemId)
                        return (
                          <li key={entry.id}>
                            <button
                              type="button"
                              disabled={!entryClickable}
                              onClick={() => onEntryClick?.(entry)}
                              className={`flex w-full items-start gap-3 py-2 pl-[46px] pr-3 text-left ${
                                entryClickable ? 'hover:bg-gray-50 dark:hover:bg-gray-800/60' : 'cursor-default'
                              }`}
                            >
                              <div className="min-w-0 flex-1">
                                <p className="text-sm text-gray-900 dark:text-gray-100">
                                  {showUserName && <span className="font-medium">{entry.userDisplayName} </span>}
                                  {translateServerMessage(entry.message)}
                                </p>
                                {showTaskTitle && entry.taskTitle && (
                                  <p className="mt-1 truncate text-[11px] uppercase tracking-wide text-gray-400 dark:text-gray-500">
                                    {entry.taskTitle}
                                  </p>
                                )}
                              </div>
                              <span className="shrink-0 text-xs text-gray-400 dark:text-gray-500">
                                {formatTime(entry.createdAt)}
                              </span>
                            </button>
                          </li>
                        )
                      })}
                    </ul>
                  )}
                </li>
              )
            })}
          </ul>
        </div>
      ))}
    </div>
  )
}
