import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import en from './locales/en.json'
import tr from './locales/tr.json'

export type Language = 'en' | 'tr'
export const LANGUAGES: { value: Language; label: string }[] = [
  { value: 'en', label: 'English' },
  { value: 'tr', label: 'Türkçe' },
]

const STORAGE_KEY = 'language'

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
