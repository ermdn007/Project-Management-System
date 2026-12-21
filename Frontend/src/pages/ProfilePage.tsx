import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import * as profileApi from '../features/profile/profileApi'
import StringListField from '../features/profile/StringListField'
import ChangePasswordForm from '../features/profile/ChangePasswordForm'

export default function ProfilePage() {
  const { t } = useTranslation()
  const [loading, setLoading] = useState(true)
  const [isEditing, setIsEditing] = useState(false)
  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [phoneNumbers, setPhoneNumbers] = useState<string[]>([])
  const [contactEmails, setContactEmails] = useState<string[]>([])
  const [saving, setSaving] = useState(false)
  const [saved, setSaved] = useState(false)

  useEffect(() => {
    profileApi.getMyProfile().then(({ data }) => {
      setFirstName(data.firstName ?? '')
      setLastName(data.lastName ?? '')
      setPhoneNumbers(data.phoneNumbers)
      setContactEmails(data.contactEmails)
      setLoading(false)
    })
  }, [])

  async function handleSave() {
    setSaving(true)
    setSaved(false)
    try {
      const { data } = await profileApi.updateMyProfile({
        firstName: firstName.trim() || null,
        lastName: lastName.trim() || null,
        phoneNumbers: phoneNumbers.map((n) => n.trim()).filter(Boolean),
        contactEmails: contactEmails.map((e) => e.trim()).filter(Boolean),
      })
      setFirstName(data.firstName ?? '')
      setLastName(data.lastName ?? '')
      setPhoneNumbers(data.phoneNumbers)
      setContactEmails(data.contactEmails)
      setIsEditing(false)
      setSaved(true)
      setTimeout(() => setSaved(false), 2000)
    } finally {
      setSaving(false)
    }
  }

  const fullName = [firstName, lastName].filter(Boolean).join(' ')

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-6">
        <div>
          <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('profile.title')}</h1>
        </div>

        <div className="space-y-4 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
          <div className="flex items-center justify-between gap-4">
            <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">{t('profile.personalInfo')}</h2>
            {!loading && (
              <div className="flex items-center gap-3">
                {saved && <span className="text-xs text-emerald-600 dark:text-emerald-400">{t('profile.saved')}</span>}
                <button
                  type="button"
                  onClick={() => setIsEditing((prev) => !prev)}
                  className="shrink-0 rounded-md border border-gray-300 px-3 py-1.5 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                >
                  {isEditing ? t('common.close') : t('common.edit')}
                </button>
              </div>
            )}
          </div>

          {loading ? (
            <p className="text-sm text-gray-400 dark:text-gray-500">{t('common.loading')}</p>
          ) : !isEditing ? (
            <div className="space-y-3 text-sm">
              <div className="space-y-1">
                <div className="text-xs font-medium text-gray-500 dark:text-gray-400">{t('profile.fullName')}</div>
                <div className="text-gray-900 dark:text-gray-100">{fullName || '—'}</div>
              </div>
              <div className="space-y-1">
                <div className="text-xs font-medium text-gray-500 dark:text-gray-400">{t('profile.phoneNumbers')}</div>
                <div className="text-gray-900 dark:text-gray-100">{phoneNumbers.length > 0 ? phoneNumbers.join(', ') : '—'}</div>
              </div>
              <div className="space-y-1">
                <div className="text-xs font-medium text-gray-500 dark:text-gray-400">{t('profile.emailAddresses')}</div>
                <div className="text-gray-900 dark:text-gray-100">{contactEmails.length > 0 ? contactEmails.join(', ') : '—'}</div>
              </div>
            </div>
          ) : (
            <>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('profile.firstName')}</label>
                  <input
                    value={firstName}
                    onChange={(e) => setFirstName(e.target.value)}
                    placeholder={t('profile.firstName')}
                    className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{t('profile.lastName')}</label>
                  <input
                    value={lastName}
                    onChange={(e) => setLastName(e.target.value)}
                    placeholder={t('profile.lastName')}
                    className="w-full rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
                  />
                </div>
              </div>

              <StringListField
                label={t('profile.phoneNumbers')}
                values={phoneNumbers}
                onChange={setPhoneNumbers}
                placeholder={t('profile.phonePlaceholder')}
                inputType="tel"
                addLabel={t('profile.addPhone')}
              />

              <StringListField
                label={t('profile.emailAddresses')}
                values={contactEmails}
                onChange={setContactEmails}
                placeholder={t('profile.emailPlaceholder')}
                inputType="email"
                addLabel={t('profile.addEmail')}
              />

              <div className="pt-1">
                <button
                  type="button"
                  onClick={handleSave}
                  disabled={saving}
                  className="rounded-md bg-[var(--accent-600)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--accent-700)] disabled:opacity-50"
                >
                  {t('common.save')}
                </button>
              </div>
            </>
          )}
        </div>

        <ChangePasswordForm />
      </div>
    </div>
  )
}
