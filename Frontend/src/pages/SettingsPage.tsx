import { useTranslation } from 'react-i18next'
import { LANGUAGES, setLanguage, type Language } from '../i18n'
import { useDateFormat, type DateFormat, type TimeFormat } from '../context/DateFormatContext'
import { useTheme, type AccentColor, type ThemeMode } from '../context/ThemeContext'

const FORMAT_OPTIONS: DateFormat[] = ['DMY', 'MDY']

const TIME_FORMAT_OPTIONS: TimeFormat[] = ['24', '12']

const MODE_OPTIONS: ThemeMode[] = ['light', 'dark']

const ACCENT_OPTIONS: { value: AccentColor; swatch: string }[] = [
  { value: 'gray', swatch: '#111827' },
  { value: 'blue', swatch: '#2563eb' },
  { value: 'purple', swatch: '#9333ea' },
  { value: 'green', swatch: '#16a34a' },
  { value: 'orange', swatch: '#ea580c' },
]

const CARD = 'rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900'
const H2 = 'text-sm font-semibold text-gray-900 dark:text-gray-100'
const DESC = 'mt-1 text-xs text-gray-500 dark:text-gray-400'

function choiceClass(active: boolean) {
  return `rounded-md border px-3 py-1.5 text-sm font-medium ${
    active
      ? 'border-[var(--accent-600)] bg-[var(--accent-600)] text-white'
      : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
  }`
}

export default function SettingsPage() {
  const { t, i18n } = useTranslation()
  const { format, setFormat, timeFormat, setTimeFormat } = useDateFormat()
  const { mode, setMode, accent, setAccent } = useTheme()

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-6">
        <div>
          <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('settings.title')}</h1>
        </div>

        <div className={CARD}>
          <h2 className={H2}>{t('settings.language.title')}</h2>
          <p className={DESC}>{t('settings.language.description')}</p>
          <div className="mt-3 flex flex-wrap gap-2">
            {LANGUAGES.map((option) => (
              <button
                key={option.value}
                type="button"
                onClick={() => setLanguage(option.value as Language)}
                className={choiceClass(i18n.language === option.value)}
              >
                {option.label}
              </button>
            ))}
          </div>
        </div>

        <div className={CARD}>
          <h2 className={H2}>{t('settings.theme.title')}</h2>
          <p className={DESC}>{t('settings.theme.description')}</p>
          <div className="mt-3 flex flex-wrap gap-2">
            {MODE_OPTIONS.map((value) => (
              <button key={value} type="button" onClick={() => setMode(value)} className={choiceClass(mode === value)}>
                {t(`settings.theme.${value}`)}
              </button>
            ))}
          </div>
        </div>

        <div className={CARD}>
          <h2 className={H2}>{t('settings.accent.title')}</h2>
          <p className={DESC}>{t('settings.accent.description')}</p>
          <div className="mt-3 flex flex-wrap gap-2">
            {ACCENT_OPTIONS.map((option) => (
              <button
                key={option.value}
                type="button"
                onClick={() => setAccent(option.value)}
                title={t(`settings.accent.${option.value}`)}
                className={`flex items-center gap-2 rounded-md border px-3 py-1.5 text-sm font-medium ${
                  accent === option.value
                    ? 'border-[var(--accent-600)] text-gray-900 dark:text-gray-100'
                    : 'border-gray-300 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800'
                }`}
              >
                <span className="h-3.5 w-3.5 shrink-0 rounded-full" style={{ backgroundColor: option.swatch }} />
                {t(`settings.accent.${option.value}`)}
              </button>
            ))}
          </div>
        </div>

        <div className={CARD}>
          <h2 className={H2}>{t('settings.dateFormat.title')}</h2>
          <p className={DESC}>{t('settings.dateFormat.description')}</p>
          <div className="mt-3 flex flex-wrap gap-2">
            {FORMAT_OPTIONS.map((value) => (
              <button key={value} type="button" onClick={() => setFormat(value)} className={choiceClass(format === value)}>
                {t(`settings.dateFormat.${value}`)}
              </button>
            ))}
          </div>
        </div>

        <div className={CARD}>
          <h2 className={H2}>{t('settings.timeFormat.title')}</h2>
          <p className={DESC}>{t('settings.timeFormat.description')}</p>
          <div className="mt-3 flex flex-wrap gap-2">
            {TIME_FORMAT_OPTIONS.map((value) => (
              <button
                key={value}
                type="button"
                onClick={() => setTimeFormat(value)}
                className={choiceClass(timeFormat === value)}
              >
                {t(`settings.timeFormat.${value}`)}
              </button>
            ))}
          </div>
        </div>
      </div>
    </div>
  )
}
