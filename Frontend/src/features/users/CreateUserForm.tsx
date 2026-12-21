import { useState, type FormEvent } from 'react'
import axios from 'axios'
import type { Role } from '../../context/AuthContext'
import type { UserPermission } from '../tasks/types'
import * as usersApi from './usersApi'

const ROLES: { value: Role; label: string }[] = [
  { value: 'CalismaYetkisi', label: 'Çalışma Yetkisi' },
  { value: 'TamYetki', label: 'Tam Yetki' },
  { value: 'Ziyaretci', label: 'Ziyaretçi' },
]

const INPUT_CLASS =
  'w-full rounded-md border border-gray-300 px-3 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100'

// Admin'in kişiye hesap açtığı form. Herkese açık kayıt sayfası kaldırıldı (güvenlik bulgusu B-01):
// hesabı Admin açar, e-posta ve ilk parolayı kişiye kendisi iletir. Parola kuralı backend'de de denetlenir.
export default function CreateUserForm({ onCreated }: { onCreated: (user: UserPermission) => void }) {
  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [phone, setPhone] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [role, setRole] = useState<Role>('CalismaYetkisi')
  const [error, setError] = useState<string | null>(null)
  const [created, setCreated] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    setCreated(null)
    setSaving(true)
    try {
      const { data } = await usersApi.createUser({ email, password, firstName, lastName, phone, role })
      onCreated(data)
      setCreated(`${data.email} hesabı oluşturuldu. E-posta ve ilk parolayı kişiye iletmeyi unutma.`)
      setFirstName('')
      setLastName('')
      setPhone('')
      setEmail('')
      setPassword('')
      setRole('CalismaYetkisi')
    } catch (err) {
      if (axios.isAxiosError(err) && err.response?.status === 409) {
        setError('Bu e-posta adresi zaten kayıtlı.')
      } else if (axios.isAxiosError(err) && typeof err.response?.data?.message === 'string') {
        setError(err.response.data.message)
      } else {
        setError('Bir şeyler ters gitti, tekrar dene.')
      }
    } finally {
      setSaving(false)
    }
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="space-y-3 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900"
    >
      <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">Kullanıcı ekle</h2>
      <p className="text-xs text-gray-500 dark:text-gray-400">
        Hesapları yalnızca yönetici açar. Parola en az 10 karakter olmalı; kişiye ilk parolayı sen iletirsin.
      </p>

      <div className="flex gap-3">
        <input
          aria-label="Ad"
          placeholder="Ad"
          required
          value={firstName}
          onChange={(e) => setFirstName(e.target.value)}
          className={INPUT_CLASS}
        />
        <input
          aria-label="Soyad"
          placeholder="Soyad"
          required
          value={lastName}
          onChange={(e) => setLastName(e.target.value)}
          className={INPUT_CLASS}
        />
      </div>
      <div className="flex gap-3">
        <input
          aria-label="Telefon"
          placeholder="Telefon"
          type="tel"
          required
          value={phone}
          onChange={(e) => setPhone(e.target.value)}
          className={INPUT_CLASS}
        />
        <select
          aria-label="Rol"
          value={role}
          onChange={(e) => setRole(e.target.value as Role)}
          className={INPUT_CLASS}
        >
          {ROLES.map((r) => (
            <option key={r.value} value={r.value}>
              {r.label}
            </option>
          ))}
        </select>
      </div>
      <input
        aria-label="E-posta"
        placeholder="E-posta"
        type="email"
        required
        value={email}
        onChange={(e) => setEmail(e.target.value)}
        className={INPUT_CLASS}
      />
      <input
        aria-label="İlk parola"
        placeholder="İlk parola (en az 10 karakter)"
        type="password"
        required
        minLength={10}
        maxLength={72}
        autoComplete="new-password"
        value={password}
        onChange={(e) => setPassword(e.target.value)}
        className={INPUT_CLASS}
      />

      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}
      {created && <p className="text-sm text-green-700 dark:text-green-400">{created}</p>}

      <button
        type="submit"
        disabled={saving}
        className="rounded-md bg-[var(--accent-600)] px-3 py-1.5 text-sm font-medium text-white hover:bg-[var(--accent-700)] disabled:opacity-50"
      >
        {saving ? 'Oluşturuluyor...' : 'Hesabı oluştur'}
      </button>
    </form>
  )
}
