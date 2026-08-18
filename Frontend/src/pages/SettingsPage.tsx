import { useDateFormat, type DateFormat, type TimeFormat } from '../context/DateFormatContext'
import { useTheme, type AccentColor, type ThemeMode } from '../context/ThemeContext'

const FORMAT_OPTIONS: { value: DateFormat; label: string }[] = [
  { value: 'DMY', label: 'Gün/Ay/Yıl (GG.AA.YYYY)' },
  { value: 'MDY', label: 'Ay/Gün/Yıl (AA.GG.YYYY)' },
]

const TIME_FORMAT_OPTIONS: { value: TimeFormat; label: string }[] = [
  { value: '24', label: '24 Saat (14:30)' },
  { value: '12', label: '12 Saat (02:30 ÖS)' },
]

const MODE_OPTIONS: { value: ThemeMode; label: string }[] = [
  { value: 'light', label: 'Açık' },
  { value: 'dark', label: 'Koyu' },
]

const ACCENT_OPTIONS: { value: AccentColor; label: string; swatch: string }[] = [
  { value: 'gray', label: 'Gri', swatch: '#111827' },
  { value: 'blue', label: 'Mavi', swatch: '#2563eb' },
  { value: 'purple', label: 'Mor', swatch: '#9333ea' },
  { value: 'green', label: 'Yeşil', swatch: '#16a34a' },
  { value: 'orange', label: 'Turuncu', swatch: '#ea580c' },
]

export default function SettingsPage() {
  const { format, setFormat, timeFormat, setTimeFormat } = useDateFormat()
  const { mode, setMode, accent, setAccent } = useTheme()

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-6">
        <div>
          <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">Ayarlar</h1>
        </div>

        <div className="rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
          <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">Tema</h2>
          <p className="mt-1 text-xs text-gray-500 dark:text-gray-400">
            Arayüzün açık veya koyu görünümde olacağını seç.
          </p>
          <div className="mt-3 flex flex-wrap gap-2">
            {MODE_OPTIONS.map((option) => (
              <button
                key={option.value}
                type="button"
                onClick={() => setMode(option.value)}
                className={`rounded-md border px-3 py-1.5 text-sm font-medium ${
                  mode === option.value
                    ? 'border-[var(--accent-600)] bg-[var(--accent-600)] text-white'
                    : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
                }`}
              >
                {option.label}
              </button>
            ))}
          </div>
        </div>

        <div className="rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
          <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">Vurgu Rengi</h2>
          <p className="mt-1 text-xs text-gray-500 dark:text-gray-400">
            Butonlar ve aktif öğeler için kullanılacak rengi seç.
          </p>
          <div className="mt-3 flex flex-wrap gap-2">
            {ACCENT_OPTIONS.map((option) => (
              <button
                key={option.value}
                type="button"
                onClick={() => setAccent(option.value)}
                title={option.label}
                className={`flex items-center gap-2 rounded-md border px-3 py-1.5 text-sm font-medium ${
                  accent === option.value
                    ? 'border-[var(--accent-600)] text-gray-900 dark:text-gray-100'
                    : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
                }`}
              >
                <span
                  className="h-3.5 w-3.5 shrink-0 rounded-full"
                  style={{ backgroundColor: option.swatch }}
                />
                {option.label}
              </button>
            ))}
          </div>
        </div>

        <div className="rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
          <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">Tarih Formatı</h2>
          <p className="mt-1 text-xs text-gray-500 dark:text-gray-400">
            Görev tarihlerini girerken kutucukların hangi sırada olacağını seç.
          </p>
          <div className="mt-3 flex flex-wrap gap-2">
            {FORMAT_OPTIONS.map((option) => (
              <button
                key={option.value}
                type="button"
                onClick={() => setFormat(option.value)}
                className={`rounded-md border px-3 py-1.5 text-sm font-medium ${
                  format === option.value
                    ? 'border-[var(--accent-600)] bg-[var(--accent-600)] text-white'
                    : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
                }`}
              >
                {option.label}
              </button>
            ))}
          </div>
        </div>

        <div className="rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
          <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">Saat Formatı</h2>
          <p className="mt-1 text-xs text-gray-500 dark:text-gray-400">
            Görev saatlerinin 24 saat mi yoksa 12 saat (ÖÖ/ÖS) düzeninde mi gösterileceğini seç.
          </p>
          <div className="mt-3 flex flex-wrap gap-2">
            {TIME_FORMAT_OPTIONS.map((option) => (
              <button
                key={option.value}
                type="button"
                onClick={() => setTimeFormat(option.value)}
                className={`rounded-md border px-3 py-1.5 text-sm font-medium ${
                  timeFormat === option.value
                    ? 'border-[var(--accent-600)] bg-[var(--accent-600)] text-white'
                    : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
                }`}
              >
                {option.label}
              </button>
            ))}
          </div>
        </div>
      </div>
    </div>
  )
}
