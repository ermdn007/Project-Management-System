import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Bell } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { TFunction } from 'i18next'
import { NOTIFICATION_CATEGORY_STYLES } from '../features/notifications/notificationCategory'
import * as notificationsApi from '../features/notifications/notificationsApi'
import type { Notification } from '../features/notifications/types'
import { deriveTaskSection } from '../lib/taskSection'
import { dateLocale } from '../lib/dateLocale'
import { translateServerMessage } from '../lib/serverMessages'

const POLL_INTERVAL_MS = 30000

// Timeline reads by recency rather than absolute clock time — "az önce" carries more at
// a glance than "14:32" would for something that just happened.
function formatRelative(value: string, t: TFunction) {
  const diffMs = Date.now() - new Date(value).getTime()
  const diffMin = Math.floor(diffMs / 60000)
  if (diffMin < 1) return t('notifications.time.justNow')
  if (diffMin < 60) return t('notifications.time.minutesAgo', { count: diffMin })
  const diffHour = Math.floor(diffMin / 60)
  if (diffHour < 24) return t('notifications.time.hoursAgo', { count: diffHour })
  const diffDay = Math.floor(diffHour / 24)
  if (diffDay === 1) return t('notifications.time.yesterday')
  if (diffDay < 7) return t('notifications.time.daysAgo', { count: diffDay })
  return new Date(value).toLocaleDateString(dateLocale(), { day: '2-digit', month: '2-digit', year: 'numeric' })
}

export default function NotificationBell() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const [unreadCount, setUnreadCount] = useState(0)
  const [open, setOpen] = useState(false)
  const [notifications, setNotifications] = useState<Notification[]>([])
  const [loading, setLoading] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    function refreshUnread() {
      notificationsApi.getUnreadCount().then(({ data }) => setUnreadCount(data))
    }
    refreshUnread()
    const interval = setInterval(refreshUnread, POLL_INTERVAL_MS)
    return () => clearInterval(interval)
  }, [])

  useEffect(() => {
    function handleClickOutside(event: MouseEvent) {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setOpen(false)
      }
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [])

  async function handleToggle() {
    const next = !open
    setOpen(next)
    if (next) {
      setLoading(true)
      try {
        const { data } = await notificationsApi.getNotifications()
        setNotifications(data)
        await notificationsApi.markAllRead()
        setNotifications((prev) => prev.map((n) => ({ ...n, isRead: true })))
        setUnreadCount(0)
      } finally {
        setLoading(false)
      }
    }
  }

  function handleNotificationClick(notification: Notification) {
    setOpen(false)
    if (notification.relatedTaskId) {
      navigate(`/tasks/${notification.relatedTaskId}`, { state: { scrollTo: deriveTaskSection(notification.message) } })
    }
  }

  return (
    <div ref={containerRef} className="relative">
      <button
        type="button"
        onClick={handleToggle}
        title={t('notifications.title')}
        className="relative flex h-10 w-full items-center justify-center rounded-md text-gray-500 hover:bg-gray-100 dark:text-gray-400 dark:hover:bg-gray-800"
      >
        <Bell size={18} strokeWidth={2} />
        {unreadCount > 0 && (
          <span className="absolute right-1.5 top-1 flex h-4 min-w-4 items-center justify-center rounded-full bg-red-600 px-1 text-[10px] font-semibold text-white">
            {unreadCount > 9 ? '9+' : unreadCount}
          </span>
        )}
      </button>

      {open && (
        <div className="absolute left-full top-0 z-50 ml-2 w-80 rounded-xl border border-gray-200 bg-white shadow-lg dark:border-gray-800 dark:bg-gray-900">
          <div className="border-b border-gray-100 px-4 py-2 text-sm font-semibold text-gray-900 dark:border-gray-800 dark:text-gray-100">
            {t('notifications.title')}
          </div>
          <div className="max-h-96 overflow-y-auto">
            {loading ? (
              <p className="px-4 py-3 text-sm text-gray-400 dark:text-gray-500">{t('common.loading')}</p>
            ) : notifications.length === 0 ? (
              <p className="px-4 py-3 text-sm text-gray-400 dark:text-gray-500">{t('notifications.empty')}</p>
            ) : (
              <ul className="relative py-2 pl-[26px] pr-2">
                <span className="absolute bottom-2 left-[9px] top-2 w-0.5 bg-gray-200 dark:bg-gray-700" />
                {notifications.map((notification) => {
                  const { icon: Icon, color } = NOTIFICATION_CATEGORY_STYLES[notification.category]
                  return (
                    <li key={notification.id} className="relative py-1">
                      <span
                        className={`absolute -left-[26px] top-2 flex h-5 w-5 items-center justify-center rounded-full border-2 ${
                          notification.isRead ? 'opacity-50' : ''
                        }`}
                        style={{ borderColor: color, backgroundColor: `${color}22`, color }}
                      >
                        <Icon size={11} strokeWidth={2.5} />
                      </span>
                      <button
                        type="button"
                        onClick={() => handleNotificationClick(notification)}
                        className="block w-full rounded-md px-2 py-1 text-left text-sm hover:bg-gray-50 dark:hover:bg-gray-800/60"
                      >
                        <p className={notification.isRead ? 'text-gray-600 dark:text-gray-400' : 'font-medium text-gray-900 dark:text-gray-100'}>
                          {translateServerMessage(notification.message)}
                        </p>
                        <p className="mt-0.5 text-xs text-gray-400 dark:text-gray-500">
                          {formatRelative(notification.createdAt, t)}
                        </p>
                      </button>
                    </li>
                  )
                })}
              </ul>
            )}
          </div>
        </div>
      )}
    </div>
  )
}
