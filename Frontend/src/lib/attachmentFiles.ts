import i18n from '../i18n'

// B-07: ekler için izin verilen dosya türleri. Sunucudaki liste (Backend/Common/FileTypePolicy.cs) esastır;
// buradaki kopya yalnızca kullanıcıya erken ve anlaşılır uyarı vermek içindir (güvenlik sunucuda sağlanır).
const ALLOWED_EXTENSIONS = [
  '.png', '.jpg', '.jpeg', '.gif', '.webp', '.mp4', '.webm', '.pdf',
  '.doc', '.xls', '.ppt', '.docx', '.xlsx', '.pptx', '.zip', '.txt', '.csv',
]

export const ATTACHMENT_ACCEPT = ALLOWED_EXTENSIONS.join(',')

const MAX_FILE_BYTES = 20 * 1024 * 1024

// Geçersiz dosya varsa kullanıcıya gösterilecek mesajı, hepsi uygunsa null döner.
export function validateAttachmentFiles(files: FileList | null): string | null {
  if (!files) return null
  for (const file of Array.from(files)) {
    const dot = file.name.lastIndexOf('.')
    const extension = dot >= 0 ? file.name.slice(dot).toLowerCase() : ''
    if (!ALLOWED_EXTENSIONS.includes(extension)) {
      return i18n.t('attachments.extensionNotAllowed', {
        fileName: file.name,
        allowed: ALLOWED_EXTENSIONS.join(', '),
      })
    }
    if (file.size > MAX_FILE_BYTES) {
      return i18n.t('attachments.tooLarge', { fileName: file.name })
    }
  }
  return null
}
