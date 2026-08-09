import { useTheme } from '../../context/ThemeContext'
import { paletteVivid } from '../../lib/colorAdapt'

export interface ProgressSegment {
  key: string
  label: string
  color: string
  count: number
}

interface Props {
  segments: ProgressSegment[]
}

export default function StatusProgressBar({ segments }: Props) {
  const { mode } = useTheme()
  const isDark = mode === 'dark'
  const total = segments.reduce((sum, s) => sum + s.count, 0)
  if (total === 0) {
    return null
  }

  return (
    <div className="space-y-1.5 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
      <div className="flex h-2.5 w-full overflow-hidden rounded-full bg-gray-200 dark:bg-gray-800">
        {segments.map((s) => {
          const pct = (s.count / total) * 100
          if (pct === 0) return null
          return (
            <div
              key={s.key}
              style={{ width: `${pct}%`, backgroundColor: paletteVivid(s.color, isDark) }}
              title={`${s.label}: %${Math.round(pct)}`}
            />
          )
        })}
      </div>
      <div className="flex flex-wrap gap-x-4 gap-y-1">
        {segments.map((s) => {
          const pct = Math.round((s.count / total) * 100)
          return (
            <div key={s.key} className="flex items-center gap-1.5 text-xs text-gray-600 dark:text-gray-400">
              <span className="h-2 w-2 shrink-0 rounded-full" style={{ backgroundColor: paletteVivid(s.color, isDark) }} />
              {s.label} · %{pct}
            </div>
          )
        })}
      </div>
    </div>
  )
}
