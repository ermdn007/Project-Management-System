import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { FileText, Paperclip } from 'lucide-react'
import { fetchFileBlob } from '../../lib/api'
import { ATTACHMENT_ACCEPT, validateAttachmentFiles } from '../../lib/attachmentFiles'
import { useBlobUrl } from './useBlobUrl'
import type { Attachment } from './types'

interface Props {
  attachments: Attachment[]
  canManage: boolean
  canUpload: boolean
  onUpload: (files: FileList) => Promise<void>
  onDelete: (attachmentId: number) => Promise<void>
  downloadPath: (attachmentId: number) => string
}

function formatSize(bytes: number) {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

// Önizlenebilen ek (resim / video): dosya başlıkla indirilip blob adresiyle gösterilir (B-05).
function MediaAttachment({ attachment, path, kind }: { attachment: Attachment; path: string; kind: 'image' | 'video' }) {
  const { t } = useTranslation()
  const { url, failed } = useBlobUrl(path)
  const box = 'flex h-20 w-20 items-center justify-center rounded-md border border-gray-200 text-[10px] text-gray-400 dark:border-gray-700'

  if (failed) return <div className={box}>{t('attachments.loadFailed')}</div>
  if (!url) return <div className={box}>...</div>

  return kind === 'image' ? (
    <a href={url} target="_blank" rel="noreferrer">
      <img
        src={url}
        alt={attachment.fileName}
        className="h-20 w-20 rounded-md border border-gray-200 object-cover dark:border-gray-700"
      />
    </a>
  ) : (
    <video controls src={url} className="h-28 max-w-[10rem] rounded-md border border-gray-200 dark:border-gray-700" />
  )
}

// Diğer dosyalar: tıklanınca başlıkla indirilir, blob adresiyle kaydedilir.
async function downloadAttachment(path: string, fileName: string) {
  const blob = await fetchFileBlob(path)
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  link.click()
  URL.revokeObjectURL(url)
}

export default function NoteAttachments({ attachments, canManage, canUpload, onUpload, onDelete, downloadPath }: Props) {
  const { t } = useTranslation()
  const fileInputRef = useRef<HTMLInputElement>(null)
  const [uploading, setUploading] = useState(false)
  const [uploadError, setUploadError] = useState<string | null>(null)

  async function handleFileChange(event: React.ChangeEvent<HTMLInputElement>) {
    const files = event.target.files
    if (!files || files.length === 0) return
    const problem = validateAttachmentFiles(files)
    setUploadError(problem)
    if (problem) {
      event.target.value = ''
      return
    }
    setUploading(true)
    try {
      await onUpload(files)
    } catch {
      setUploadError(t('attachments.uploadFailed'))
    } finally {
      setUploading(false)
      event.target.value = ''
    }
  }

  if (attachments.length === 0 && !canUpload) {
    return null
  }

  return (
    <div className="space-y-1.5">
      {attachments.length > 0 && (
        <div className="flex flex-wrap gap-2">
          {attachments.map((a) => {
            const isImage = a.contentType.startsWith('image/') && a.contentType !== 'image/svg+xml'
            const isVideo = a.contentType.startsWith('video/')
            const path = downloadPath(a.id)

            return (
              <div key={a.id} className="group relative">
                {isImage ? (
                  <MediaAttachment attachment={a} path={path} kind="image" />
                ) : isVideo ? (
                  <MediaAttachment attachment={a} path={path} kind="video" />
                ) : (
                  <button
                    type="button"
                    onClick={() => downloadAttachment(path, a.fileName)}
                    className="flex items-center gap-1.5 rounded-md border border-gray-200 bg-white px-2 py-1.5 text-xs text-gray-700 hover:bg-gray-50 dark:border-gray-700 dark:bg-gray-900 dark:text-gray-300 dark:hover:bg-gray-800"
                  >
                    <FileText size={14} strokeWidth={2} className="shrink-0 text-gray-400 dark:text-gray-500" />
                    <span className="max-w-[8rem] truncate">{a.fileName}</span>
                    <span className="text-gray-400 dark:text-gray-500">({formatSize(a.sizeBytes)})</span>
                  </button>
                )}
                {canManage && (
                  <button
                    type="button"
                    onClick={() => onDelete(a.id)}
                    title={t('attachments.deleteTitle')}
                    className="absolute -right-1.5 -top-1.5 hidden h-5 w-5 items-center justify-center rounded-full bg-red-600 text-xs text-white hover:bg-red-700 group-hover:flex"
                  >
                    ×
                  </button>
                )}
              </div>
            )
          })}
        </div>
      )}

      {canUpload && (
        <>
          <input ref={fileInputRef} type="file" multiple accept={ATTACHMENT_ACCEPT} className="hidden" onChange={handleFileChange} />
          {uploadError && <p className="text-xs text-red-600 dark:text-red-400">{uploadError}</p>}
          <button
            type="button"
            disabled={uploading}
            onClick={() => fileInputRef.current?.click()}
            className="inline-flex items-center gap-1.5 rounded-md border border-gray-300 px-2 py-1 text-[11px] font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-50 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
          >
            {uploading ? (
              t('common.loading')
            ) : (
              <>
                <Paperclip size={12} strokeWidth={2} />
                {t('attachments.addFiles')}
              </>
            )}
          </button>
        </>
      )}
    </div>
  )
}
