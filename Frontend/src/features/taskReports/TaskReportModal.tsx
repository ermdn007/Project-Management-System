import { useDateFormat } from '../../context/DateFormatContext'
import { useTheme } from '../../context/ThemeContext'
import { paletteSwatch } from '../../lib/colorAdapt'
import { displayName } from '../../lib/userDisplay'
import { PRIORITY_LABELS } from '../tasks/types'
import type { TaskReportDetail } from './types'

interface Props {
  report: TaskReportDetail
  onClose: () => void
}

function Field({ label, value, full }: { label: string; value: string; full?: boolean }) {
  return (
    <div className={full ? 'col-span-2 space-y-0.5' : 'space-y-0.5'}>
      <div className="text-xs font-medium text-gray-500 dark:text-gray-400">{label}</div>
      <div className="whitespace-pre-wrap">{value}</div>
    </div>
  )
}

export default function TaskReportModal({ report, onClose }: Props) {
  const { format: dateFormat, timeFormat } = useDateFormat()
  const { mode } = useTheme()
  const isDark = mode === 'dark'
  const { task, table, workLogs, usedTags } = report.content

  function formatDate(value: string | null) {
    if (!value) return '—'
    const [y, m, d] = value.split('-')
    return dateFormat === 'DMY' ? `${d}.${m}.${y}` : `${m}.${d}.${y}`
  }

  function formatDateTime(value: string) {
    return new Date(value).toLocaleString('tr-TR', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      hour12: timeFormat === '12',
    })
  }

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" onClick={onClose}>
      <div
        className="flex max-h-[90vh] w-full max-w-3xl flex-col overflow-hidden rounded-xl bg-white shadow-lg dark:bg-gray-900"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="no-print flex shrink-0 items-center justify-between border-b border-gray-200 px-5 py-3 dark:border-gray-800">
          <h3 className="text-sm font-semibold text-gray-900 dark:text-gray-100">Rapor</h3>
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={() => window.print()}
              className="rounded-md bg-[var(--accent-600)] px-3 py-1.5 text-xs font-medium text-white hover:bg-[var(--accent-700)]"
            >
              Yazdır
            </button>
            <button
              type="button"
              onClick={onClose}
              className="rounded-md border border-gray-300 px-3 py-1.5 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
            >
              Kapat
            </button>
          </div>
        </div>

        <div className="report-print-area overflow-y-auto p-6 text-sm text-gray-900 dark:text-gray-100">
          <div className="mb-4 space-y-1 border-b border-gray-200 pb-4 dark:border-gray-800">
            <h1 className="text-lg font-semibold">{task.title}</h1>
            <p className="text-xs text-gray-500 dark:text-gray-400">
              Oluşturuldu: {formatDateTime(report.generatedAt)} · {report.generatedByName}
            </p>
          </div>

          <div className="grid grid-cols-2 gap-4">
            <Field label="Durum" value={task.isRoutine && task.isResolved ? 'Sonuçlandı' : task.status.name} />
            <Field label="Öncelik" value={PRIORITY_LABELS[task.priority]} />
            <Field
              label="Başlangıç Tarihi"
              value={task.isRoutine ? formatDateTime(task.createdAt) : formatDate(task.startDate)}
            />
            <Field label="Bitiş Tarihi" value={formatDate(task.endDate)} />
            {task.isRoutine && <Field label="Talep Eden" value={task.requester ? displayName(task.requester) : '—'} />}
            <Field
              label={task.isRoutine ? 'Sorumlular' : 'Atananlar'}
              value={task.assignees.length > 0 ? task.assignees.map((a) => displayName(a)).join(', ') : 'Atanan yok'}
              full
            />
            {task.isRoutine && task.description && <Field label="Açıklama" value={task.description} full />}
            {task.isRoutine && task.dutyDescription && <Field label="Görev" value={task.dutyDescription} full />}
            {task.isResolved && task.resultNote && <Field label="Sonuç Notu" value={task.resultNote} full />}
          </div>

          {usedTags.length > 0 && (
            <div className="mt-4">
              <div className="mb-1 text-xs font-medium text-gray-500 dark:text-gray-400">Kullanılan Etiketler</div>
              <div className="flex flex-wrap gap-1">
                {usedTags.map((tag) => (
                  <span
                    key={tag.id}
                    className="rounded-full px-2 py-0.5 text-xs font-medium text-gray-800"
                    style={paletteSwatch(tag.color ?? '#e5e7eb', isDark)}
                  >
                    {tag.name}
                  </span>
                ))}
              </div>
            </div>
          )}

          {table && table.columns.length > 0 && (
            <div className="mt-4">
              <div className="mb-1 text-xs font-medium text-gray-500 dark:text-gray-400">{table.name || 'Özel Tablo'}</div>
              <table className="w-full border-collapse text-xs">
                <thead>
                  <tr>
                    {table.columns.map((c) => (
                      <th
                        key={c.id}
                        className="border border-gray-300 bg-gray-100 p-1.5 text-left dark:border-gray-700 dark:bg-gray-800"
                      >
                        {c.name || '—'}
                      </th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {table.rows.map((row) => (
                    <tr key={row.id}>
                      {table.columns.map((c) => {
                        const cell = row.cells[c.id]
                        return (
                          <td key={c.id} className="border border-gray-300 p-1.5 align-top dark:border-gray-700">
                            {cell?.value && <div>{cell.value}</div>}
                            {cell && cell.tags.length > 0 && (
                              <div className="mt-1 flex flex-wrap gap-1">
                                {cell.tags.map((t) => (
                                  <span
                                    key={t.id}
                                    className="rounded-full px-1.5 py-0.5 text-[10px] font-medium text-gray-800"
                                    style={paletteSwatch(t.color ?? '#e5e7eb', isDark)}
                                  >
                                    {t.name}
                                  </span>
                                ))}
                              </div>
                            )}
                          </td>
                        )
                      })}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {workLogs && workLogs.length > 0 && (
            <div className="mt-4 space-y-2">
              <div className="text-xs font-medium text-gray-500 dark:text-gray-400">İş Akışı Kayıtları</div>
              <ul className="space-y-2">
                {workLogs.map((log) => (
                  <li key={log.id} className="rounded-md border border-gray-200 p-2 dark:border-gray-700">
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-medium">{log.note}</span>
                      <span
                        className={
                          log.isResolved ? 'text-emerald-700 dark:text-emerald-400' : 'text-amber-700 dark:text-amber-400'
                        }
                      >
                        {log.isResolved ? 'Sonuçlandı' : 'Devam Ediyor'}
                      </span>
                    </div>
                    {log.description && <p className="mt-1 text-gray-600 dark:text-gray-400">{log.description}</p>}
                    {log.resultNote && <p className="mt-1 text-gray-600 dark:text-gray-400">Sonuç: {log.resultNote}</p>}
                    <p className="mt-1 text-[11px] text-gray-400 dark:text-gray-500">
                      {formatDateTime(log.createdAt)}
                      {log.createdByName && ` · ${log.createdByName}`}
                    </p>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>
      </div>
    </div>
  )
}
