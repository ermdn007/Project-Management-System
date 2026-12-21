import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useDateFormat, type DateFormat } from '../context/DateFormatContext'

interface Props {
  value: string | null
  onChange: (value: string | null) => void
  className?: string
  disabled?: boolean
}

function isoToDisplay(iso: string | null, format: DateFormat): string {
  if (!iso) return ''
  const [y, m, d] = iso.split('-')
  return format === 'DMY' ? `${d}/${m}/${y}` : `${m}/${d}/${y}`
}

function displayToIso(text: string, format: DateFormat): string | null {
  const parts = text.trim().split(/[./-]/)
  if (parts.length !== 3) return null
  const [first, second, yearPart] = parts
  const [dayPart, monthPart] = format === 'DMY' ? [first, second] : [second, first]
  const day = Number(dayPart)
  const month = Number(monthPart)
  const year = Number(yearPart)
  if (!day || !month || yearPart.length !== 4 || day > 31 || month > 12) return null
  return `${String(year).padStart(4, '0')}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`
}

// Strips anything that isn't a digit and inserts "/" after the day and month groups as
// the user types, e.g. "16082026" progressively becomes "16", "16/08", "16/08/2026".
function maskDateInput(raw: string): string {
  const digits = raw.replace(/\D/g, '').slice(0, 8)
  let out = digits.slice(0, 2)
  if (digits.length > 2) out += '/' + digits.slice(2, 4)
  if (digits.length > 4) out += '/' + digits.slice(4, 8)
  return out
}

export default function DateField({ value, onChange, className, disabled }: Props) {
  const { t } = useTranslation()
  const { format } = useDateFormat()
  const [draft, setDraft] = useState(() => isoToDisplay(value, format))

  useEffect(() => {
    setDraft(isoToDisplay(value, format))
  }, [value, format])

  // Only propagate up (and thus hit the API) once the field loses focus — never on every
  // keystroke, so an in-progress, still-incomplete date never fires a real update.
  function handleBlur() {
    if (draft.trim() === '') {
      if (value !== null) onChange(null)
      return
    }
    const iso = displayToIso(draft, format)
    if (iso) {
      if (iso !== value) onChange(iso)
      setDraft(isoToDisplay(iso, format))
    } else {
      setDraft(isoToDisplay(value, format))
    }
  }

  function handleClear() {
    setDraft('')
    onChange(null)
  }

  return (
    <div className={`flex items-center gap-1 ${className ?? ''}`}>
      <input
        type="text"
        inputMode="numeric"
        value={draft}
        disabled={disabled}
        onChange={(e) => setDraft(maskDateInput(e.target.value))}
        onBlur={handleBlur}
        placeholder={format === 'DMY' ? t('dateField.placeholder.dmy') : t('dateField.placeholder.mdy')}
        className="w-24 rounded border border-gray-300 px-2 py-1 text-sm focus:border-gray-500 focus:outline-none disabled:cursor-not-allowed disabled:bg-gray-100 disabled:text-gray-400 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100 dark:disabled:bg-gray-900 dark:disabled:text-gray-600"
      />
      {value && !disabled && (
        <button
          type="button"
          onClick={handleClear}
          title={t('dateField.clear')}
          className="text-gray-400 hover:text-gray-700 dark:text-gray-600 dark:hover:text-gray-300"
        >
          ×
        </button>
      )}
    </div>
  )
}
