import type { Role } from '../context/AuthContext'

export const ROLE_LABELS: Record<Role, string> = {
  Admin: 'Admin',
  TamYetki: 'Tam Yetki',
  CalismaYetkisi: 'Çalışma Yetkisi',
  Ziyaretci: 'Ziyaretçi',
}
