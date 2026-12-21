import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import * as usersApi from '../features/users/usersApi'
import type { UserPermission } from '../features/tasks/types'
import { displayName, initials } from '../lib/userDisplay'
import { ROLE_LABELS } from '../lib/roleLabels'

export default function ActivityPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const [users, setUsers] = useState<UserPermission[]>([])
  const [loading, setLoading] = useState(true)
  const [search, setSearch] = useState('')

  useEffect(() => {
    usersApi
      .getUserPermissions()
      .then(({ data }) => setUsers(data))
      .finally(() => setLoading(false))
  }, [])

  const filteredUsers = users.filter((user) => {
    const term = search.trim().toLowerCase()
    if (!term) return true
    return user.email.toLowerCase().includes(term) || displayName(user).toLowerCase().includes(term)
  })

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-4">
        <div>
          <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('activity.title')}</h1>
          <p className="text-sm text-gray-500 dark:text-gray-400">
            {t('activity.subtitle')}
          </p>
        </div>

        <input
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          placeholder={t('activity.searchPlaceholder')}
          className="w-full rounded-md border border-gray-300 px-3 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
        />

        {loading ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
        ) : filteredUsers.length === 0 ? (
          <p className="rounded-xl border border-dashed border-gray-300 p-8 text-center text-sm text-gray-500 dark:border-gray-700 dark:text-gray-400">
            {t('activity.noMatchingEmployees')}
          </p>
        ) : (
          <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
            {filteredUsers.map((user) => (
              <button
                key={user.id}
                type="button"
                onClick={() => navigate(`/activity/${user.id}`)}
                className="flex items-center gap-3 rounded-xl border border-gray-200 bg-white p-3 text-left shadow-sm hover:bg-gray-50 dark:border-gray-800 dark:bg-gray-900 dark:hover:bg-gray-800/60"
              >
                <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-teal-500 text-sm font-semibold text-white">
                  {initials(user)}
                </span>
                <div className="min-w-0 flex-1">
                  <p className="truncate text-sm font-medium text-gray-900 dark:text-gray-100">
                    {displayName(user)}
                  </p>
                  <p className="truncate text-xs text-gray-500 dark:text-gray-400">{user.email}</p>
                </div>
                <span className="shrink-0 rounded-full bg-gray-100 px-2.5 py-1 text-xs font-medium text-gray-600 dark:bg-gray-800 dark:text-gray-300">
                  {ROLE_LABELS[user.role]}
                </span>
              </button>
            ))}
          </div>
        )}
      </div>
    </div>
  )
}
