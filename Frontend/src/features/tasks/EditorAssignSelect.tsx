import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { displayName } from '../../lib/userDisplay'
import { ROLE_LABEL_KEYS } from '../../lib/roleLabels'
import type { EditorRole, UserSummary } from './types'

interface Grant {
  userId: number
  role: EditorRole
}

interface Props {
  users: UserSummary[]
  grants: Grant[]
  onChange: (grants: Grant[]) => void
  disabled?: boolean
}

const ROLE_OPTIONS: { value: EditorRole }[] = [
  { value: 'TamYetki' },
  { value: 'CalismaYetkisi' },
]

// Picks who gets "Yetkilendir" access to this one task, and at which level (Tam Yetki or
// Çalışma Yetkisi) — the grant only applies to this task, the person's global role never changes.
export default function EditorAssignSelect({ users, grants, onChange, disabled }: Props) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)
  const selectedIds = grants.map((g) => g.userId)

  useEffect(() => {
    function handleClickOutside(event: MouseEvent) {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setOpen(false)
      }
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [])

  function toggle(userId: number) {
    if (selectedIds.includes(userId)) {
      onChange(grants.filter((g) => g.userId !== userId))
    } else {
      // Varsayılan olarak kişinin genel rolünü öner: zaten Tam Yetkiliyse Tam Yetki,
      // aksi halde (Çalışma Yetkisi/Ziyaretçi/Admin) Çalışma Yetkisi — admin isterse
      // elle Tam Yetkiye çıkarabilir, ama açılışta otomatik tam yetki seçili gelmesin.
      const user = users.find((u) => u.id === userId)
      const defaultRole: EditorRole = user?.role === 'TamYetki' ? 'TamYetki' : 'CalismaYetkisi'
      onChange([...grants, { userId, role: defaultRole }])
    }
  }

  function setRole(userId: number, role: EditorRole) {
    onChange(grants.map((g) => (g.userId === userId ? { ...g, role } : g)))
  }

  const label =
    grants.length === 0
      ? t('assignSelect.selectAssignee')
      : users
          .filter((user) => selectedIds.includes(user.id))
          .map((user) => displayName(user))
          .join(', ')

  return (
    <div ref={containerRef} className="relative">
      <button
        type="button"
        disabled={disabled}
        onClick={() => setOpen((prev) => !prev)}
        className="w-full truncate rounded-md border border-gray-300 px-2 py-1.5 text-left text-sm hover:bg-gray-50 disabled:cursor-not-allowed disabled:bg-gray-100 disabled:text-gray-400 disabled:hover:bg-gray-100 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100 dark:hover:bg-gray-700 dark:disabled:bg-gray-900 dark:disabled:text-gray-600 dark:disabled:hover:bg-gray-900"
        title={label}
      >
        {label}
      </button>
      {open && !disabled && (
        <div className="absolute z-10 mt-1 w-64 rounded-md border border-gray-200 bg-white p-2 shadow-lg dark:border-gray-700 dark:bg-gray-800">
          {users.length === 0 && <p className="text-sm text-gray-500 dark:text-gray-400">{t('assignSelect.noUsers')}</p>}
          {users.map((user) => {
            const grant = grants.find((g) => g.userId === user.id)
            return (
              <div
                key={user.id}
                className="flex items-center gap-2 rounded px-1 py-1 text-sm text-gray-900 hover:bg-gray-50 dark:text-gray-100 dark:hover:bg-gray-700"
              >
                <label className="flex min-w-0 flex-1 items-center gap-2">
                  <input type="checkbox" checked={grant !== undefined} onChange={() => toggle(user.id)} />
                  <span className="truncate">{displayName(user)}</span>
                </label>
                {grant && (
                  <select
                    value={grant.role}
                    onChange={(e) => setRole(user.id, e.target.value as EditorRole)}
                    title={t('assignSelect.roleTitle')}
                    className="shrink-0 rounded border border-gray-300 bg-white px-1 py-0.5 text-[10px] dark:border-gray-600 dark:bg-gray-900 dark:text-gray-100"
                  >
                    {ROLE_OPTIONS.map((r) => (
                      <option key={r.value} value={r.value}>
                        {t(ROLE_LABEL_KEYS[r.value])}
                      </option>
                    ))}
                  </select>
                )}
              </div>
            )
          })}
        </div>
      )}
    </div>
  )
}
