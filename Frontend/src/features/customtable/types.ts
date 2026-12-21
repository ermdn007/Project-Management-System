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
  labelKey: string
  hex: string
}

export const COLOR_PALETTE: NamedColor[] = [
  { labelKey: 'colorPicker.colors.red', hex: '#fca5a5' },
  { labelKey: 'colorPicker.colors.orange', hex: '#fdba74' },
  { labelKey: 'colorPicker.colors.amber', hex: '#fcd34d' },
  { labelKey: 'colorPicker.colors.yellow', hex: '#fde047' },
  { labelKey: 'colorPicker.colors.lime', hex: '#bef264' },
  { labelKey: 'colorPicker.colors.green', hex: '#86efac' },
  { labelKey: 'colorPicker.colors.emerald', hex: '#6ee7b7' },
  { labelKey: 'colorPicker.colors.teal', hex: '#5eead4' },
  { labelKey: 'colorPicker.colors.cyan', hex: '#67e8f9' },
  { labelKey: 'colorPicker.colors.sky', hex: '#7dd3fc' },
  { labelKey: 'colorPicker.colors.blue', hex: '#93c5fd' },
  { labelKey: 'colorPicker.colors.indigo', hex: '#a5b4fc' },
  { labelKey: 'colorPicker.colors.violet', hex: '#c4b5fd' },
  { labelKey: 'colorPicker.colors.purple', hex: '#d8b4fe' },
  { labelKey: 'colorPicker.colors.fuchsia', hex: '#f0abfc' },
  { labelKey: 'colorPicker.colors.pink', hex: '#f9a8d4' },
  { labelKey: 'colorPicker.colors.rose', hex: '#fda4af' },
  { labelKey: 'colorPicker.colors.gray', hex: '#d1d5db' },
  { labelKey: 'colorPicker.colors.slate', hex: '#cbd5e1' },
  { labelKey: 'colorPicker.colors.stone', hex: '#d6d3d1' },
]

export const QUICK_COLORS: NamedColor[] = [
  { labelKey: 'colorPicker.colors.green', hex: '#86efac' },
  { labelKey: 'colorPicker.colors.yellow', hex: '#fde047' },
  { labelKey: 'colorPicker.colors.red', hex: '#fca5a5' },
]
