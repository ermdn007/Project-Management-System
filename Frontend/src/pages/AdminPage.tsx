import { useEffect, useState } from 'react'
import { Clock, Download, Trash2 } from 'lucide-react'
import ConfirmDialog from '../components/ConfirmDialog'
import DateField from '../components/DateField'
import { useAuth, type Role } from '../context/AuthContext'
import type { UserPermission } from '../features/tasks/types'
import * as usersApi from '../features/users/usersApi'
import CreateUserForm from '../features/users/CreateUserForm'
import { displayName } from '../lib/userDisplay'
import { ROLE_LABELS } from '../lib/roleLabels'

const ASSIGNABLE_ROLES: { value: Role; label: string }[] = [
  { value: 'TamYetki', label: 'Tam Yetki' },
  { value: 'CalismaYetkisi', label: 'Çalışma Yetkisi' },
  { value: 'Ziyaretci', label: 'Ziyaretçi' },
]

function formatDatePart(value: string) {
  return new Date(value).toLocaleDateString('tr-TR', { day: '2-digit', month: '2-digit', year: 'numeric' })
}

export default function AdminPage() {
  const { userId: currentUserId } = useAuth()
  const [users, setUsers] = useState<UserPermission[]>([])
  const [loading, setLoading] = useState(true)
  const [search, setSearch] = useState('')

  const [tempUserId, setTempUserId] = useState<number | null>(null)
  const [tempRole, setTempRole] = useState<Role>('TamYetki')
  const [tempDate, setTempDate] = useState<string | null>(null)

  const [deleteTarget, setDeleteTarget] = useState<UserPermission | null>(null)

  useEffect(() => {
    usersApi
      .getUserPermissions()
      .then((res) => setUsers(res.data))
      .finally(() => setLoading(false))
  }, [])

  const filteredUsers = users.filter((u) => {
    const term = search.trim().toLowerCase()
    return (
      u.email.toLowerCase().includes(term) ||
      displayName(u).toLowerCase().includes(term)
    )
  })

  const eligibleForTemporary = users.filter((u) => u.role !== 'Admin' && !u.anonymizedAt)
  const activeTemporary = users.filter((u) => u.previousRole !== null && u.temporaryRoleExpiresAt !== null)

  async function handleRoleChange(id: number, role: Role) {
    const { data } = await usersApi.setUserPermission(id, role)
    setUsers((prev) => prev.map((u) => (u.id === id ? data : u)))
  }

  async function handleGrantTemporary() {
    if (tempUserId === null || !tempDate) return
    // A calendar date, not a clock time — the grant runs through the end of that day.
    const expiresAt = new Date(`${tempDate}T23:59:59`).toISOString()
    const { data } = await usersApi.setTemporaryPermission(tempUserId, tempRole, expiresAt)
    setUsers((prev) => prev.map((u) => (u.id === tempUserId ? data : u)))
    setTempUserId(null)
    setTempDate(null)
  }

  async function handleCancelTemporary(id: number) {
    const { data } = await usersApi.cancelTemporaryPermission(id)
    setUsers((prev) => prev.map((u) => (u.id === id ? data : u)))
  }

  // KVKK madde 11 erişim/taşınabilirlik talebi karşılığı: kullanıcının tüm kişisel
  // verisini JSON olarak indirir. Blob + geçici <a>, tarayıcı içi bir indirme — dışarıya
  // hiçbir şey gönderilmez.
  async function handleExport(user: UserPermission) {
    const { data } = await usersApi.exportUserData(user.id)
    const blob = new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' })
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = `${user.email}-veri.json`
    link.click()
    URL.revokeObjectURL(url)
  }

  async function handleAnonymize() {
    if (!deleteTarget) return
    const { data } = await usersApi.anonymizeUser(deleteTarget.id)
    setUsers((prev) => prev.map((u) => (u.id === deleteTarget.id ? data : u)))
    setDeleteTarget(null)
  }

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-4">
        <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">Yönetim</h1>

        {loading ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">Yükleniyor...</p>
        ) : (
          <>
            <CreateUserForm onCreated={(created) => setUsers((prev) => [...prev, created])} />

            <div className="space-y-2 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
              <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">Yetkilendir</h2>
              <p className="text-xs text-gray-500 dark:text-gray-400">
                Tam Yetki her şeyi düzenleyebilir. Çalışma Yetkisi tablo sütunlarını, görev
                detaylarını değiştiremez ve yeni proje/görev oluşturamaz. Ziyaretçi sadece görüntüler.
              </p>

              <input
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="İsim veya e-posta ara..."
                className="w-full rounded-md border border-gray-300 px-3 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
              />

              <div className="divide-y divide-gray-100 pt-2 dark:divide-gray-800">
                {filteredUsers.length === 0 ? (
                  <p className="py-2 text-sm text-gray-400 dark:text-gray-500">Eşleşen kullanıcı yok.</p>
                ) : (
                  filteredUsers.map((user) => (
                    <div key={user.id} className="flex items-center justify-between gap-3 py-2">
                      <span
                        className={`min-w-0 truncate text-sm ${
                          user.anonymizedAt
                            ? 'italic text-gray-400 dark:text-gray-600'
                            : 'text-gray-900 dark:text-gray-100'
                        }`}
                        title={user.email}
                      >
                        {displayName(user)}
                      </span>
                      <div className="flex shrink-0 items-center gap-1.5">
                        {user.anonymizedAt ? (
                          <span className="rounded-full bg-gray-100 px-2.5 py-1 text-xs font-medium text-gray-500 dark:bg-gray-800 dark:text-gray-400">
                            Silinmiş (KVKK)
                          </span>
                        ) : user.role === 'Admin' ? (
                          <span className="rounded-full bg-[var(--accent-600)] px-2.5 py-1 text-xs font-medium text-white">
                            Admin
                          </span>
                        ) : (
                          <>
                            <select
                              value={user.role}
                              onChange={(e) => handleRoleChange(user.id, e.target.value as Role)}
                              className="rounded-md border border-gray-300 px-2 py-1 text-xs font-medium text-gray-700 focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                            >
                              {ASSIGNABLE_ROLES.map((r) => (
                                <option key={r.value} value={r.value}>
                                  {r.label}
                                </option>
                              ))}
                            </select>
                            <button
                              type="button"
                              onClick={() => handleExport(user)}
                              title="Kullanıcı verisini dışa aktar (KVKK)"
                              className="rounded-md p-1.5 text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:hover:bg-gray-800 dark:hover:text-gray-300"
                            >
                              <Download size={14} strokeWidth={2} />
                            </button>
                            {user.id !== currentUserId && (
                              <button
                                type="button"
                                onClick={() => setDeleteTarget(user)}
                                title="Kullanıcı verisini sil (KVKK)"
                                className="rounded-md p-1.5 text-gray-400 hover:bg-red-50 hover:text-red-600 dark:hover:bg-red-950/40 dark:hover:text-red-400"
                              >
                                <Trash2 size={14} strokeWidth={2} />
                              </button>
                            )}
                          </>
                        )}
                      </div>
                    </div>
                  ))
                )}
              </div>
            </div>

            <div className="space-y-3 rounded-xl border border-gray-200 bg-white p-4 shadow-sm dark:border-gray-800 dark:bg-gray-900">
              <div>
                <h2 className="flex items-center gap-2 text-sm font-semibold text-gray-900 dark:text-gray-100">
                  <Clock size={15} strokeWidth={2} className="text-amber-500" />
                  Geçici Yetkilendirme
                </h2>
                <p className="mt-1 text-xs text-gray-500 dark:text-gray-400">
                  Bir kullanıcıya seçtiğin tarihe kadar geçerli olacak farklı bir yetki ver. O günün
                  sonunda kullanıcı otomatik olarak önceki rolüne döner — üstteki asıl yetkilendirmeden
                  bağımsız, ayrı bir işlemdir.
                </p>
              </div>

              <div className="flex flex-wrap items-end gap-2 rounded-md border border-gray-200 bg-gray-50 p-3 dark:border-gray-800 dark:bg-gray-800/40">
                <div className="space-y-1">
                  <label className="block text-[11px] font-medium text-gray-500 dark:text-gray-400">Kullanıcı</label>
                  <select
                    value={tempUserId ?? ''}
                    onChange={(e) => setTempUserId(e.target.value === '' ? null : Number(e.target.value))}
                    className="rounded-md border border-gray-300 px-2 py-1.5 text-xs font-medium text-gray-700 focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                  >
                    <option value="">Seç...</option>
                    {eligibleForTemporary.map((u) => (
                      <option key={u.id} value={u.id}>
                        {displayName(u)}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-1">
                  <label className="block text-[11px] font-medium text-gray-500 dark:text-gray-400">Yeni rol</label>
                  <select
                    value={tempRole}
                    onChange={(e) => setTempRole(e.target.value as Role)}
                    className="rounded-md border border-gray-300 px-2 py-1.5 text-xs font-medium text-gray-700 focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                  >
                    {ASSIGNABLE_ROLES.map((r) => (
                      <option key={r.value} value={r.value}>
                        {r.label}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-1">
                  <label className="block text-[11px] font-medium text-gray-500 dark:text-gray-400">Bitiş tarihi</label>
                  <DateField value={tempDate} onChange={setTempDate} />
                </div>
                <button
                  type="button"
                  onClick={handleGrantTemporary}
                  disabled={tempUserId === null || !tempDate}
                  className="rounded-md bg-[var(--accent-600)] px-3 py-1.5 text-xs font-medium text-white hover:bg-[var(--accent-700)] disabled:cursor-not-allowed disabled:opacity-50"
                >
                  Ver
                </button>
              </div>

              <div className="divide-y divide-gray-100 dark:divide-gray-800">
                {activeTemporary.length === 0 ? (
                  <p className="py-1 text-xs text-gray-400 dark:text-gray-500">Şu an aktif bir geçici yetki yok.</p>
                ) : (
                  activeTemporary.map((user) => (
                    <div key={user.id} className="flex items-center justify-between gap-3 py-2">
                      <div className="min-w-0">
                        <span className="block truncate text-sm text-gray-900 dark:text-gray-100">{displayName(user)}</span>
                        <span className="block text-xs text-amber-600 dark:text-amber-400">
                          {ROLE_LABELS[user.role]} · {formatDatePart(user.temporaryRoleExpiresAt!)} tarihine kadar · sonra {ROLE_LABELS[user.previousRole!]}'a döner
                        </span>
                      </div>
                      <button
                        type="button"
                        onClick={() => handleCancelTemporary(user.id)}
                        className="shrink-0 rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
                      >
                        Şimdi bitir
                      </button>
                    </div>
                  ))
                )}
              </div>
            </div>
          </>
        )}

        {deleteTarget && (
          <ConfirmDialog
            title="Kullanıcı verisini sil (KVKK)"
            message={`"${displayName(deleteTarget)}" kişisinin adı, e-postası ve telefon numaraları kalıcı olarak silinecek, hesabı bir daha giriş yapamayacak. Bu işlem geri alınamaz — geçmiş görev/not kayıtları "Silinmiş Kullanıcı" olarak kalmaya devam eder.`}
            confirmLabel="Verisini Sil"
            onCancel={() => setDeleteTarget(null)}
            onConfirm={handleAnonymize}
          />
        )}
      </div>
    </div>
  )
}
