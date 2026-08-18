import type { CSSProperties } from 'react'

// The palette in features/customtable/types.ts is a set of light pastels tuned for a
// white background. Rendered as-is against the app's dark surfaces (or under the
// dark:text-gray-100 default), they either look washed out or leave text unreadable.
// These helpers derive a dark-mode-appropriate tone from the SAME hue instead of
// maintaining a second hand-picked palette, so any existing stored hex still works.

function hexToHsl(hex: string): [number, number, number] {
  const r = parseInt(hex.slice(1, 3), 16) / 255
  const g = parseInt(hex.slice(3, 5), 16) / 255
  const b = parseInt(hex.slice(5, 7), 16) / 255
  const max = Math.max(r, g, b)
  const min = Math.min(r, g, b)
  let h = 0
  let s = 0
  const l = (max + min) / 2

  if (max !== min) {
    const d = max - min
    s = l > 0.5 ? d / (2 - max - min) : d / (max + min)
    switch (max) {
      case r:
        h = (g - b) / d + (g < b ? 6 : 0)
        break
      case g:
        h = (b - r) / d + 2
        break
      default:
        h = (r - g) / d + 4
    }
    h /= 6
  }

  return [h * 360, s * 100, l * 100]
}

function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value))
}

function hslToHex(h: number, s: number, l: number): string {
  const sf = s / 100
  const lf = l / 100
  const k = (n: number) => (n + h / 30) % 12
  const a = sf * Math.min(lf, 1 - lf)
  const f = (n: number) => lf - a * Math.max(-1, Math.min(k(n) - 3, Math.min(9 - k(n), 1)))
  const toHex = (x: number) => Math.round(x * 255).toString(16).padStart(2, '0')
  return `#${toHex(f(0))}${toHex(f(8))}${toHex(f(4))}`
}

function hslToRgba(h: number, s: number, l: number, alpha: number): string {
  const hex = hslToHex(h, s, l)
  const r = parseInt(hex.slice(1, 3), 16)
  const g = parseInt(hex.slice(3, 5), 16)
  const b = parseInt(hex.slice(5, 7), 16)
  return `rgba(${r}, ${g}, ${b}, ${alpha})`
}

/** Solid swatch with text sitting directly on it (table cells/columns, tag chips). */
export function paletteSwatch(hex: string | null | undefined, isDark: boolean): CSSProperties | undefined {
  if (!hex) return undefined
  if (!isDark) return { backgroundColor: hex }

  const [h, s] = hexToHsl(hex)
  return {
    backgroundColor: hslToHex(h, clamp(s + 15, 55, 85), 36),
    color: hslToHex(h, clamp(s + 10, 0, 85), 86),
  }
}

/** Background tint behind normal (dark:text-gray-*) text, e.g. a status-tinted row —
 *  needs to actually read as "this row is colored" at a glance, not just a hint of it. */
export function paletteTint(hex: string | null | undefined, isDark: boolean): CSSProperties | undefined {
  if (!hex) return undefined

  const [h, s] = hexToHsl(hex)
  if (!isDark) {
    return { backgroundColor: hslToRgba(h, clamp(s, 45, 80), 68, 0.55) }
  }
  return { backgroundColor: hslToRgba(h, clamp(s + 10, 35, 75), 40, 0.55) }
}

/** Small decorative dot/segment with no text on it — just needs to stay vivid on dark. */
export function paletteVivid(hex: string, isDark: boolean): string {
  if (!isDark) return hex
  const [h, s] = hexToHsl(hex)
  return hslToHex(h, clamp(s + 10, 0, 90), 62)
}
