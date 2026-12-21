import axios from 'axios'

// Backend address. Vite bakes VITE_* variables into the bundle at build time, so a
// production build sets VITE_API_URL (see .env.example); local dev falls back to localhost.
const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5132'

export const api = axios.create({
  baseURL: API_URL,
})

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// B-04: backend token'ı iptal ettiyse (parola değişti, hesap silindi) 401 döner; oturumu temizleyip girişe gönder.
// Giriş isteğinin kendi 401'i (yanlış parola) bu akışa girmez.
api.interceptors.response.use(
  (response) => response,
  (error) => {
    const isLoginRequest = String(error.config?.url ?? '').includes('/api/auth/login')
    if (error.response?.status === 401 && !isLoginRequest && localStorage.getItem('token')) {
      for (const key of ['token', 'userId', 'email', 'role', 'canCreate']) {
        localStorage.removeItem(key)
      }
      window.location.assign('/login')
    }
    return Promise.reject(error)
  },
)

// B-05: dosyalar (ekler) Authorization başlığıyla indirilip Blob olarak alınır. Eskiden <img>/<video>
// adresine ?access_token=<JWT> ekleniyordu; adres geçmişe ve sunucu günlüklerine düştüğü için kaldırıldı.
export async function fetchFileBlob(path: string): Promise<Blob> {
  const { data } = await api.get<Blob>(path, { responseType: 'blob' })
  return data
}
