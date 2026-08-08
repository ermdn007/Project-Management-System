import axios from 'axios'

export const api = axios.create({
  baseURL: 'http://localhost:5132',
})

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// <img>/<video>/<a> tags can't attach an Authorization header, so file downloads
// carry the JWT as a query param instead (backend accepts it only on that route).
export function fileUrl(path: string) {
  const token = localStorage.getItem('token')
  return `${api.defaults.baseURL}${path}?access_token=${token ?? ''}`
}
