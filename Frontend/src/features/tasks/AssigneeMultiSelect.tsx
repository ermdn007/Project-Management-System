import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { displayName } from '../../lib/userDisplay'
import type { UserSummary } from './types'

interface Props {
  users: UserSummary[]
  selectedIds: number[]
  onChange: (ids: number[]) => void
  disabled?: boolean
}

export default function AssigneeMultiSelect({ users, selectedIds, onChange, disabled }: Props) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    function handleClickOutside(event: MouseEvent) {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setOpen(false)
      }
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [])

  function toggle(id: number) {
    if (selectedIds.includes(id)) {
      onChange(selectedIds.filter((existingId) => existingId !== id))
    } else {
      onChange([...selectedIds, id])
    }
  }

  const label =
    selectedIds.length === 0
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
        <div className="absolute z-10 mt-1 w-48 rounded-md border border-gray-200 bg-white p-2 shadow-lg dark:border-gray-700 dark:bg-gray-800">
          {users.length === 0 && <p className="text-sm text-gray-500 dark:text-gray-400">{t('assignSelect.noUsers')}</p>}
          {users.map((user) => (
            <label
              key={user.id}
              className="flex items-center gap-2 rounded px-1 py-1 text-sm text-gray-900 hover:bg-gray-50 dark:text-gray-100 dark:hover:bg-gray-700"
            >
              <input
                type="checkbox"
                checked={selectedIds.includes(user.id)}
                onChange={() => toggle(user.id)}
              />
              {displayName(user)}
            </label>
          ))}
        </div>
      )}
    </div>
  )
}
