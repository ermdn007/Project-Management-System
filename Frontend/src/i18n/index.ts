import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'

export type Language = 'en' | 'tr'
export const LANGUAGES: { value: Language; label: string }[] = [
  { value: 'en', label: 'English' },
  { value: 'tr', label: 'Türkçe' },
]

const STORAGE_KEY = 'language'

// Every file in locales/<lang>/ is one screen/area (settings.json, sidebar.json, ...) and holds
// its own top-level key(s). Vite merges them here, so adding a screen = adding one file per language.
function loadLocale(files: Record<string, { default: Record<string, unknown> }>) {
  return Object.values(files).reduce<Record<string, unknown>>((all, file) => Object.assign(all, file.default), {})
}
const en = loadLocale(import.meta.glob('./locales/en/*.json', { eager: true }))
const tr = loadLocale(import.meta.glob('./locales/tr/*.json', { eager: true }))

function loadLanguage(): Language {
  const stored = localStorage.getItem(STORAGE_KEY)
  return stored === 'tr' ? 'tr' : 'en' // English is the default and the fallback
}

void i18n.use(initReactI18next).init({
  resources: { en: { translation: en }, tr: { translation: tr } },
  lng: loadLanguage(),
  fallbackLng: 'en',
  interpolation: { escapeValue: false }, // React already escapes output
})

document.documentElement.lang = i18n.language

export function setLanguage(next: Language) {
  localStorage.setItem(STORAGE_KEY, next)
  document.documentElement.lang = next
  void i18n.changeLanguage(next)
}

export default i18n
