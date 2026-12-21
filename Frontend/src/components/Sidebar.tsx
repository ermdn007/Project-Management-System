import { useState } from 'react'
import { NavLink } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import {
  Home,
  Folder,
  Repeat,
  BarChart3,
  User,
  Calendar,
  Trash2,
  Settings,
  Shield,
  Activity,
  LogOut,
  Menu,
  type LucideIcon,
} from 'lucide-react'
import { useAuth } from '../context/AuthContext'
import ConfirmDialog from './ConfirmDialog'
import NotificationBell from './NotificationBell'

const NAV_ITEMS: { to: string; labelKey: string; icon: LucideIcon }[] = [
  { to: '/', labelKey: 'sidebar.nav.home', icon: Home },
  { to: '/projects', labelKey: 'sidebar.nav.projects', icon: Folder },
  { to: '/routine', labelKey: 'sidebar.nav.routine', icon: Repeat },
  { to: '/reports', labelKey: 'sidebar.nav.reports', icon: BarChart3 },
  { to: '/profile', labelKey: 'sidebar.nav.profile', icon: User },
  { to: '/calendar', labelKey: 'sidebar.nav.calendar', icon: Calendar },
  { to: '/trash', labelKey: 'sidebar.nav.trash', icon: Trash2 },
  { to: '/settings', labelKey: 'sidebar.nav.settings', icon: Settings },
]

const ADMIN_NAV_ITEMS: { to: string; labelKey: string; icon: LucideIcon }[] = [
  { to: '/activity', labelKey: 'sidebar.nav.activity', icon: Activity },
  { to: '/admin', labelKey: 'sidebar.nav.admin', icon: Shield },
]

export default function Sidebar() {
  const { t } = useTranslation()
  const [expanded, setExpanded] = useState(false)
  const [confirmLogout, setConfirmLogout] = useState(false)
  const { role, logout } = useAuth()
  const navItems = role === 'Admin' ? [...NAV_ITEMS, ...ADMIN_NAV_ITEMS] : NAV_ITEMS

  return (
    <aside
      className={`sticky top-0 flex h-screen shrink-0 flex-col border-r border-gray-200 bg-white transition-all duration-200 dark:border-gray-800 dark:bg-gray-900 ${
        expanded ? 'w-52' : 'w-14'
      }`}
    >
      <button
        type="button"
        onClick={() => setExpanded((prev) => !prev)}
        title={expanded ? t('sidebar.collapse') : t('sidebar.expand')}
        className="flex h-12 w-full shrink-0 items-center gap-2 overflow-hidden px-2 hover:bg-gray-100 dark:hover:bg-gray-800"
      >
        <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[var(--accent-600)] text-xs font-bold text-white">
          PT
        </span>
        {expanded && (
          <>
            <span className="truncate text-sm font-semibold text-gray-900 dark:text-gray-100">{t('sidebar.brand')}</span>
            <Menu size={16} className="ml-auto shrink-0 text-gray-400 dark:text-gray-500" />
          </>
        )}
      </button>
      <div className="px-2">
        <NotificationBell />
      </div>
      <nav className="flex flex-1 flex-col gap-1 p-2">
        {navItems.map((item) => {
          const Icon = item.icon
          return (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/'}
              title={t(item.labelKey)}
              className={({ isActive }) =>
                `flex items-center gap-3 overflow-hidden rounded-md px-2.5 py-2 text-sm font-medium ${
                  isActive
                    ? 'bg-[var(--accent-600)] text-white'
                    : 'text-gray-600 hover:bg-gray-100 dark:text-gray-400 dark:hover:bg-gray-800'
                }`
              }
            >
              <Icon size={18} strokeWidth={2} className="shrink-0" />
              {expanded && <span className="truncate">{t(item.labelKey)}</span>}
            </NavLink>
          )
        })}
      </nav>
      <div className="p-2">
        <button
          type="button"
          onClick={() => setConfirmLogout(true)}
          title={t('sidebar.logout')}
          className="flex w-full items-center gap-3 overflow-hidden rounded-md px-2.5 py-2 text-sm font-medium text-gray-600 hover:bg-gray-100 dark:text-gray-400 dark:hover:bg-gray-800"
        >
          <LogOut size={18} strokeWidth={2} className="shrink-0" />
          {expanded && <span className="truncate">{t('sidebar.logout')}</span>}
        </button>
      </div>

      {confirmLogout && (
        <ConfirmDialog
          title={t('sidebar.logoutTitle')}
          message={t('sidebar.logoutMessage')}
          confirmLabel={t('sidebar.logout')}
          onCancel={() => setConfirmLogout(false)}
          onConfirm={() => {
            setConfirmLogout(false)
            logout()
          }}
        />
      )}
    </aside>
  )
}
