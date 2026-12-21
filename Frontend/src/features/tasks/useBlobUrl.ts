import { useEffect, useState } from 'react'
import { fetchFileBlob } from '../../lib/api'

// B-05: resim / video önizlemesi için dosyayı başlıkla (token adreste değil) indirir ve geçici bir
// blob adresi üretir; bileşen kalkınca ya da yol değişince adres serbest bırakılır.
export function useBlobUrl(path: string) {
  const [url, setUrl] = useState<string | null>(null)
  const [failed, setFailed] = useState(false)

  useEffect(() => {
    let objectUrl: string | null = null
    let cancelled = false
    setUrl(null)
    setFailed(false)
    fetchFileBlob(path)
      .then((blob) => {
        if (cancelled) return
        objectUrl = URL.createObjectURL(blob)
        setUrl(objectUrl)
      })
      .catch(() => {
        if (!cancelled) setFailed(true)
      })
    return () => {
      cancelled = true
      if (objectUrl) URL.revokeObjectURL(objectUrl)
    }
  }, [path])

  return { url, failed }
}
