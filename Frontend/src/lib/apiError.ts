import axios from 'axios'
import i18n from '../i18n'

type ApiErrorData = {
  code?: unknown
  message?: unknown
  args?: unknown
}

// Translates the backend error code via errors.<code>; falls back to the server's English message,
// then to the caller-provided fallback.
export function getApiErrorMessage(error: unknown, fallback: string): string {
  if (!axios.isAxiosError(error)) return fallback

  const data = error.response?.data as ApiErrorData | undefined
  if (data && typeof data.code === 'string') {
    const key = `errors.${data.code}`
    if (i18n.exists(key)) {
      const args =
        typeof data.args === 'object' && data.args !== null
          ? (data.args as Record<string, unknown>)
          : undefined
      return args ? i18n.t(key, args) : i18n.t(key)
    }
  }

  if (data && typeof data.message === 'string') return data.message
  return fallback
}
