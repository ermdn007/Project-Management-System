import i18n from '../i18n'

// The four statuses the app creates itself are stored in Turkish in the database (migration seed +
// the daily-tasks status). They are shown in the selected language; any status a user created or
// renamed is shown exactly as stored. The stored name stays the identity (never change it here).
const DEFAULT_STATUS_KEYS: Record<string, string> = {
  Yapılacak: 'todo',
  'Devam Ediyor': 'inProgress',
  Bitti: 'done',
  'Günlük Görevler': 'dailyTasks',
}

export function statusLabel(name: string): string {
  const key = DEFAULT_STATUS_KEYS[name]
  return key ? i18n.t(`statuses.defaults.${key}`) : name
}
