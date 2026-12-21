import i18n from '../i18n'
import type { Role } from '../context/AuthContext'

export const ROLE_LABEL_KEYS: Record<Role, string> = {
  Admin: 'roles.admin',
  TamYetki: 'roles.fullAccess',
  CalismaYetkisi: 'roles.workAccess',
  Ziyaretci: 'roles.visitor',
}

// Getters resolve the current language at access time (during render), so language
// switches update existing callers that still read ROLE_LABELS[role].
export const ROLE_LABELS: Record<Role, string> = {
  get Admin() {
    return i18n.t(ROLE_LABEL_KEYS.Admin)
  },
  get TamYetki() {
    return i18n.t(ROLE_LABEL_KEYS.TamYetki)
  },
  get CalismaYetkisi() {
    return i18n.t(ROLE_LABEL_KEYS.CalismaYetkisi)
  },
  get Ziyaretci() {
    return i18n.t(ROLE_LABEL_KEYS.Ziyaretci)
  },
}
