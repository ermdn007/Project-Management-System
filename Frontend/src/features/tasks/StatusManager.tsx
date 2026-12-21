import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import axios from 'axios'
import { getApiErrorMessage } from '../../lib/apiError'
import ColorPicker from '../customtable/ColorPicker'
import type { Status } from './types'

interface Props {
  statuses: Status[]
  onCreate: (name: string) => Promise<void>
  onRename: (id: number, name: string) => Promise<void>
  onDelete: (id: number) => Promise<void>
  onSetColor: (id: number, color: string | null) => Promise<void>
  onCancel?: () => void
}

export default function StatusManager({ statuses, onCreate, onRename, onDelete, onSetColor, onCancel }: Props) {
  const { t } = useTranslation()
  const [newName, setNewName] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [openColorId, setOpenColorId] = useState<number | null>(null)

  async function handleAdd(event: FormEvent) {
    event.preventDefault()
    if (!newName.trim()) return
    setError(null)
    try {
      await onCreate(newName.trim())
      setNewName('')
    } catch {
      setError(t('statuses.addFailed'))
    }
  }

  async function handleDelete(id: number) {
    setError(null)
    try {
      await onDelete(id)
    } catch (err) {
      if (axios.isAxiosError(err) && err.response?.status === 409) {
        setError(getApiErrorMessage(err, t('statuses.deleteFailed')))
      } else {
        setError(t('statuses.deleteFailed'))
      }
    }
  }

  return (
    <div className="relative space-y-2 rounded-xl border border-gray-200 bg-white p-4 pr-10 shadow-sm dark:border-gray-800 dark:bg-gray-900">
      {onCancel && (
        <button
          type="button"
          onClick={onCancel}
          title={t('statuses.cancel')}
          className="absolute right-2 top-2 rounded px-1.5 py-0.5 text-sm text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:text-gray-500 dark:hover:bg-gray-800 dark:hover:text-gray-300"
        >
          ✕
        </button>
      )}

      <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">{t('statuses.title')}</h2>

      {statuses.map((status) => (
        <div key={status.id} className="space-y-1">
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={() => setOpenColorId((prev) => (prev === status.id ? null : status.id))}
              title={t('statuses.chooseColor')}
              className="h-5 w-5 shrink-0 rounded-full border border-gray-300 dark:border-gray-600"
              style={{ backgroundColor: status.color ?? '#ffffff' }}
            />
            <input
              defaultValue={status.name}
              onBlur={(e) => {
                const value = e.target.value.trim()
                if (value && value !== status.name) {
                  onRename(status.id, value)
                } else {
                  e.target.value = status.name
                }
              }}
              className="flex-1 rounded-md border border-gray-300 px-2 py-1 text-sm dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            />
            <button
              type="button"
              onClick={() => handleDelete(status.id)}
              className="text-sm text-red-600 hover:underline dark:text-red-400"
            >
              {t('common.delete')}
            </button>
          </div>
          {openColorId === status.id && (
            <div className="rounded-md border border-gray-200 dark:border-gray-700">
              <ColorPicker
                currentColor={status.color}
                onSelect={(color) => {
                  onSetColor(status.id, color)
                  setOpenColorId(null)
                }}
              />
            </div>
          )}
        </div>
      ))}

      <form onSubmit={handleAdd} className="flex items-center gap-2 pt-2">
        <input
          value={newName}
          onChange={(e) => setNewName(e.target.value)}
          placeholder={t('statuses.newStatusPlaceholder')}
          className="flex-1 rounded-md border border-gray-300 px-2 py-1 text-sm dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
        />
        <button
          type="submit"
          className="rounded-md bg-[var(--accent-600)] px-3 py-1 text-sm font-medium text-white hover:bg-[var(--accent-700)]"
        >
          {t('common.add')}
        </button>
      </form>

      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}
    </div>
  )
}
