import { createContext, useContext, useEffect, useState, type ReactNode } from 'react'
import { useAuth } from './AuthContext'

export type DateFormat = 'DMY' | 'MDY'
export type TimeFormat = '24' | '12'

interface DateFormatContextValue {
  format: DateFormat
  setFormat: (format: DateFormat) => void
  timeFormat: TimeFormat
  setTimeFormat: (format: TimeFormat) => void
}

const DateFormatContext = createContext<DateFormatContextValue | undefined>(undefined)

const DATE_STORAGE_KEY = 'dateFormat'
const TIME_STORAGE_KEY = 'timeFormat'

function dateKey(userId: number | null) {
  return `${DATE_STORAGE_KEY}:${userId ?? 'anon'}`
}

function timeKey(userId: number | null) {
  return `${TIME_STORAGE_KEY}:${userId ?? 'anon'}`
}

function loadFormat(userId: number | null): DateFormat {
  const stored = localStorage.getItem(dateKey(userId))
  return stored === 'MDY' ? 'MDY' : 'DMY'
}

function loadTimeFormat(userId: number | null): TimeFormat {
  const stored = localStorage.getItem(timeKey(userId))
  return stored === '12' ? '12' : '24'
}

export function DateFormatProvider({ children }: { children: ReactNode }) {
  const { userId } = useAuth()
  const [format, setFormatState] = useState<DateFormat>(() => loadFormat(userId))
  const [timeFormat, setTimeFormatState] = useState<TimeFormat>(() => loadTimeFormat(userId))

  // DateFormatProvider is mounted once at the app root, so it must react to the
  // logged-in user changing (logout -> different login) rather than only reading
  // localStorage once at mount — otherwise the previous user's format would leak.
  useEffect(() => {
    setFormatState(loadFormat(userId))
    setTimeFormatState(loadTimeFormat(userId))
  }, [userId])

  function setFormat(next: DateFormat) {
    localStorage.setItem(dateKey(userId), next)
    setFormatState(next)
  }

  function setTimeFormat(next: TimeFormat) {
    localStorage.setItem(timeKey(userId), next)
    setTimeFormatState(next)
  }

  return (
    <DateFormatContext.Provider value={{ format, setFormat, timeFormat, setTimeFormat }}>
      {children}
    </DateFormatContext.Provider>
  )
}

export function useDateFormat() {
  const context = useContext(DateFormatContext)
  if (!context) {
    throw new Error('useDateFormat must be used within a DateFormatProvider')
  }
  return context
}
