import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import axios from 'axios'
import { useAuth } from '../../context/AuthContext'
import * as profileApi from './profileApi'

const INPUT_CLASS =
  'w-full rounded-md border border-gray-300 px-3 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100'

// Güvenlik bulgusu B-09: hesabı Admin açıp ilk parolayı ilettiği için kişi bu parolayı
// ilk girişten sonra kendisi değiştirebilmeli. Kural (en az 10 karakter) backend'de de denetlenir.
export default function ChangePasswordForm() {
  const { t } = useTranslation()
  const { login } = useAuth()
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [repeat, setRepeat] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [done, setDone] = useState(false)
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    setDone(false)
    if (next !== repeat) {
      setError(t('profile.password.mismatch'))
      return
    }
    setSaving(true)
    try {
      // Parola değişince eski token'lar iptal olur (B-04); backend taze token döner, oturum sürsün.
      const { data } = await profileApi.changeMyPassword(current, next)
      login(data.token, data.id, data.email, data.role)
      setDone(true)
      setCurrent('')
      setNext('')
      setRepeat('')
    } catch (err) {
      if (axios.isAxiosError(err) && typeof err.response?.data?.message === 'string') {
        setError(err.response.data.message)
      } else if (axios.isAxiosError(err) && err.response?.status === 429) {
        setError(t('profile.password.tooManyAttempts'))
      } else {
        setError(t('profile.password.genericError'))
      }
    } finally {
      setSaving(false)
    }
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="space-y-3 rounded-xl border border-gray-200 bg-white p-6 shadow-sm dark:border-gray-800 dark:bg-gray-900"
    >
      <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">{t('profile.password.title')}</h2>
      <input
        aria-label={t('profile.password.current')}
        placeholder={t('profile.password.current')}
        type="password"
        required
        autoComplete="current-password"
        value={current}
        onChange={(e) => setCurrent(e.target.value)}
        className={INPUT_CLASS}
      />
      <input
        aria-label={t('profile.password.new')}
        placeholder={t('profile.password.newPlaceholder')}
        type="password"
        required
        minLength={10}
        maxLength={72}
        autoComplete="new-password"
        value={next}
        onChange={(e) => setNext(e.target.value)}
        className={INPUT_CLASS}
      />
      <input
        aria-label={t('profile.password.repeat')}
        placeholder={t('profile.password.repeat')}
        type="password"
        required
        autoComplete="new-password"
        value={repeat}
        onChange={(e) => setRepeat(e.target.value)}
        className={INPUT_CLASS}
      />
      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}
      {done && <p className="text-sm text-green-700 dark:text-green-400">{t('profile.password.changed')}</p>}
      <button
        type="submit"
        disabled={saving}
        className="rounded-md bg-[var(--accent-600)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--accent-700)] disabled:opacity-50"
      >
        {saving ? t('profile.password.saving') : t('profile.password.submit')}
      </button>
    </form>
  )
}
