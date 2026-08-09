export interface Column {
  id: number
  name: string
  order: number
  color: string | null
}

export interface Tag {
  id: number
  name: string
  color: string | null
}

export interface Cell {
  value: string | null
  color: string | null
  tags: Tag[]
}

export interface Row {
  id: number
  cells: Record<number, Cell>
  color: string | null
  hasSubTable: boolean
}

export interface CustomTable {
  name: string | null
  columns: Column[]
  rows: Row[]
}

export interface NamedColor {
  name: string
  hex: string
}

export const COLOR_PALETTE: NamedColor[] = [
  { name: 'Kırmızı', hex: '#fca5a5' },
  { name: 'Turuncu', hex: '#fdba74' },
  { name: 'Kehribar', hex: '#fcd34d' },
  { name: 'Sarı', hex: '#fde047' },
  { name: 'Limon', hex: '#bef264' },
  { name: 'Yeşil', hex: '#86efac' },
  { name: 'Zümrüt', hex: '#6ee7b7' },
  { name: 'Deniz Yeşili', hex: '#5eead4' },
  { name: 'Camgöbeği', hex: '#67e8f9' },
  { name: 'Gökyüzü', hex: '#7dd3fc' },
  { name: 'Mavi', hex: '#93c5fd' },
  { name: 'Çivit', hex: '#a5b4fc' },
  { name: 'Menekşe', hex: '#c4b5fd' },
  { name: 'Mor', hex: '#d8b4fe' },
  { name: 'Fuşya', hex: '#f0abfc' },
  { name: 'Pembe', hex: '#f9a8d4' },
  { name: 'Gül', hex: '#fda4af' },
  { name: 'Gri', hex: '#d1d5db' },
  { name: 'Arduvaz', hex: '#cbd5e1' },
  { name: 'Taş', hex: '#d6d3d1' },
]

export const QUICK_COLORS: NamedColor[] = [
  { name: 'Yeşil', hex: '#86efac' },
  { name: 'Sarı', hex: '#fde047' },
  { name: 'Kırmızı', hex: '#fca5a5' },
]
