import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Folder, Repeat, Calendar, User, Trash2, Settings, Shield, Activity, GripVertical, Pencil, Check, type LucideIcon } from 'lucide-react'
import { useAuth } from '../context/AuthContext'
import { displayName } from '../lib/userDisplay'
import type { UserSummary } from '../features/tasks/types'
import * as usersApi from '../features/users/usersApi'

interface Tile {
  to: string
  icon: LucideIcon
  labelKey: string
  descriptionKey: string
  tint: string
}

const TILES: Tile[] = [
  { to: '/projects', icon: Folder, labelKey: 'home.tiles.projects.label', descriptionKey: 'home.tiles.projects.description', tint: 'bg-blue-500' },
  { to: '/routine', icon: Repeat, labelKey: 'home.tiles.routine.label', descriptionKey: 'home.tiles.routine.description', tint: 'bg-amber-500' },
  { to: '/calendar', icon: Calendar, labelKey: 'home.tiles.calendar.label', descriptionKey: 'home.tiles.calendar.description', tint: 'bg-rose-500' },
  { to: '/profile', icon: User, labelKey: 'home.tiles.profile.label', descriptionKey: 'home.tiles.profile.description', tint: 'bg-violet-500' },
  { to: '/trash', icon: Trash2, labelKey: 'home.tiles.trash.label', descriptionKey: 'home.tiles.trash.description', tint: 'bg-slate-500' },
  { to: '/settings', icon: Settings, labelKey: 'home.tiles.settings.label', descriptionKey: 'home.tiles.settings.description', tint: 'bg-emerald-500' },
]

const ADMIN_TILES: Tile[] = [
  { to: '/activity', icon: Activity, labelKey: 'home.tiles.activity.label', descriptionKey: 'home.tiles.activity.description', tint: 'bg-cyan-500' },
  { to: '/admin', icon: Shield, labelKey: 'home.tiles.admin.label', descriptionKey: 'home.tiles.admin.description', tint: 'bg-teal-500' },
]

const ORDER_STORAGE_PREFIX = 'homeTileOrder'

// Keeps whatever the user previously arranged, drops tiles that no longer exist, and
// appends any new ones (e.g. role changed to Admin) at the end instead of losing them.
function loadTileOrder(userId: number, defaultOrder: string[]): string[] {
  try {
    const stored = localStorage.getItem(`${ORDER_STORAGE_PREFIX}:${userId}`)
    const parsed = stored ? (JSON.parse(stored) as string[]) : null
    if (parsed) {
      const known = parsed.filter((to) => defaultOrder.includes(to))
      const missing = defaultOrder.filter((to) => !known.includes(to))
      return [...known, ...missing]
    }
  } catch {
    // fall through to default
  }
  return defaultOrder
}

export default function HomePage() {
  const { t } = useTranslation()
  const { email, role, userId } = useAuth()
  const [users, setUsers] = useState<UserSummary[]>([])
  const [isEditing, setIsEditing] = useState(false)
  const [order, setOrder] = useState<string[]>([])
  const draggedTile = useRef<string | null>(null)

  useEffect(() => {
    usersApi.getUsers().then(({ data }) => setUsers(data))
  }, [])

  const tiles = role === 'Admin' ? [...TILES, ...ADMIN_TILES] : TILES

  // Deliberately keyed on [userId, role] rather than `tiles` (a new array every render) —
  // this should only re-derive the order when the tile set actually could have changed.
  useEffect(() => {
    if (userId === null) return
    setOrder(loadTileOrder(userId, tiles.map((t) => t.to)))
  }, [userId, role])

  function handleDrop(targetTo: string) {
    const draggedTo = draggedTile.current
    draggedTile.current = null
    if (!draggedTo || draggedTo === targetTo) return

    const next = [...order]
    next.splice(next.indexOf(draggedTo), 1)
    next.splice(next.indexOf(targetTo), 0, draggedTo)
    setOrder(next)
    if (userId !== null) {
      localStorage.setItem(`${ORDER_STORAGE_PREFIX}:${userId}`, JSON.stringify(next))
    }
  }

  const me = users.find((u) => u.id === userId)
  const greetingName = me ? displayName(me) : email
  const orderedTiles = order
    .map((to) => tiles.find((t) => t.to === to))
    .filter((t): t is Tile => t !== undefined)

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-4xl space-y-6">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('home.title')}</h1>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              {t('home.greeting')}{' '}<span className="font-medium text-gray-900 dark:text-gray-100">{greetingName}</span>
            </p>
          </div>
          <button
            type="button"
            onClick={() => setIsEditing((prev) => !prev)}
            className={`inline-flex shrink-0 items-center gap-1.5 rounded-md border px-3 py-1.5 text-sm font-medium ${
              isEditing
                ? 'border-[var(--accent-600)] bg-[var(--accent-600)] text-white'
                : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
            }`}
          >
            {isEditing ? <Check size={15} strokeWidth={2} /> : <Pencil size={15} strokeWidth={2} />}
            {isEditing ? t('home.editingDone') : t('common.edit')}
          </button>
        </div>

        {isEditing && (
          <p className="text-xs text-gray-400 dark:text-gray-500">
            {t('home.editHint')}
          </p>
        )}

        <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
          {orderedTiles.map((tile) => {
            const Icon = tile.icon
            const cardClass =
              'group flex flex-col gap-3 rounded-2xl border border-gray-200 bg-white p-4 text-left shadow-sm transition dark:border-gray-800 dark:bg-gray-900'

            if (isEditing) {
              return (
                <div
                  key={tile.to}
                  draggable
                  onDragStart={() => {
                    draggedTile.current = tile.to
                  }}
                  onDragOver={(e) => e.preventDefault()}
                  onDrop={() => handleDrop(tile.to)}
                  className={`${cardClass} cursor-grab border-dashed active:cursor-grabbing`}
                >
                  <div className="flex items-center justify-between">
                    <span className={`flex h-10 w-10 items-center justify-center rounded-xl text-white shadow-sm ${tile.tint}`}>
                      <Icon size={20} strokeWidth={2} />
                    </span>
                    <GripVertical size={16} strokeWidth={2} className="text-gray-300 dark:text-gray-600" />
                  </div>
                  <div>
                    <div className="text-sm font-semibold text-gray-900 dark:text-gray-100">{t(tile.labelKey)}</div>
                    <div className="mt-0.5 text-xs leading-snug text-gray-400 dark:text-gray-500">{t(tile.descriptionKey)}</div>
                  </div>
                </div>
              )
            }

            return (
              <Link key={tile.to} to={tile.to} className={`${cardClass} hover:-translate-y-0.5 hover:shadow-md`}>
                <span className={`flex h-10 w-10 items-center justify-center rounded-xl text-white shadow-sm transition group-hover:scale-105 ${tile.tint}`}>
                  <Icon size={20} strokeWidth={2} />
                </span>
                <div>
                  <div className="text-sm font-semibold text-gray-900 dark:text-gray-100">{t(tile.labelKey)}</div>
                  <div className="mt-0.5 text-xs leading-snug text-gray-400 dark:text-gray-500">{t(tile.descriptionKey)}</div>
                </div>
              </Link>
            )
          })}
        </div>
      </div>
    </div>
  )
}
