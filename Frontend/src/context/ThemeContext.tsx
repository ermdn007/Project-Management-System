import { createContext, useContext, useEffect, useState, type ReactNode } from 'react'
import { useAuth } from './AuthContext'

export type ThemeMode = 'light' | 'dark'
export type AccentColor = 'gray' | 'blue' | 'purple' | 'green' | 'orange'

interface ThemeContextValue {
  mode: ThemeMode
  setMode: (mode: ThemeMode) => void
  accent: AccentColor
  setAccent: (accent: AccentColor) => void
}

const ThemeContext = createContext<ThemeContextValue | undefined>(undefined)

const MODE_STORAGE_KEY = 'themeMode'
const ACCENT_STORAGE_KEY = 'themeAccent'

function modeKey(userId: number | null) {
  return `${MODE_STORAGE_KEY}:${userId ?? 'anon'}`
}

function accentKey(userId: number | null) {
  return `${ACCENT_STORAGE_KEY}:${userId ?? 'anon'}`
}

function loadMode(userId: number | null): ThemeMode {
  const stored = localStorage.getItem(modeKey(userId))
  return stored === 'dark' ? 'dark' : 'light'
}

function loadAccent(userId: number | null): AccentColor {
  const stored = localStorage.getItem(accentKey(userId))
  return stored === 'blue' || stored === 'purple' || stored === 'green' || stored === 'orange' ? stored : 'gray'
}

export function ThemeProvider({ children }: { children: ReactNode }) {
  const { userId } = useAuth()
  const [mode, setModeState] = useState<ThemeMode>(() => loadMode(userId))
  const [accent, setAccentState] = useState<AccentColor>(() => loadAccent(userId))

  // ThemeProvider is mounted once at the app root, so it must react to the
  // logged-in user changing (logout -> different login) rather than only reading
  // localStorage once at mount — otherwise the previous user's theme would leak.
  useEffect(() => {
    setModeState(loadMode(userId))
    setAccentState(loadAccent(userId))
  }, [userId])

  useEffect(() => {
    document.documentElement.classList.toggle('dark', mode === 'dark')
  }, [mode])

  useEffect(() => {
    document.documentElement.dataset.accent = accent
  }, [accent])

  function setMode(next: ThemeMode) {
    localStorage.setItem(modeKey(userId), next)
    setModeState(next)
  }

  function setAccent(next: AccentColor) {
    localStorage.setItem(accentKey(userId), next)
    setAccentState(next)
  }

  return (
    <ThemeContext.Provider value={{ mode, setMode, accent, setAccent }}>{children}</ThemeContext.Provider>
  )
}

export function useTheme() {
  const context = useContext(ThemeContext)
  if (!context) {
    throw new Error('useTheme must be used within a ThemeProvider')
  }
  return context
}
