import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import MonthCalendar from '../features/calendar/MonthCalendar'
import * as tasksApi from '../features/tasks/tasksApi'
import type { TaskItem } from '../features/tasks/types'

export default function CalendarPage() {
  const { t } = useTranslation()
  const [tasks, setTasks] = useState<TaskItem[]>([])
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    tasksApi
      .getTasks(true)
      .then((res) => setTasks(res.data))
      .finally(() => setLoading(false))
  }, [])

  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-5xl space-y-4">
        <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('calendar.title')}</h1>

        {loading ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t('common.loading')}</p>
        ) : (
          <MonthCalendar tasks={tasks} />
        )}
      </div>
    </div>
  )
}
