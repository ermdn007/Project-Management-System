import i18n from '../i18n'

// Locale used by toLocaleDateString / toLocaleString. Call it at the moment of formatting
// (inside the formatting function, during render) so a language switch is picked up.
// English uses en-GB: day first and 24-hour clock, matching the app's default date/time format.
export function dateLocale(): string {
  return i18n.language === 'tr' ? 'tr-TR' : 'en-GB'
}
