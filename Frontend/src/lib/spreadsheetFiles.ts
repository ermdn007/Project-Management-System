// Excel (.xlsx) and CSV reading / writing for the custom tables.
// Kütüphaneler (read-excel-file, write-excel-file) yalnız gerektiğinde, dinamik olarak yüklenir.
// Not: eski ikili .xls biçimi desteklenmez (bkz. docs/guvenlik/BULGULAR.md, B-08).

import i18n from '../i18n'

export type SpreadsheetRows = (string | number | boolean | Date | null)[][]

export const IMPORT_ACCEPT = '.xlsx,.csv'

// Erken uyarı sınırları. Asıl koruma sunucudadır (CustomTableService.MaxRestore*); değerler aynı tutulur.
export const MAX_IMPORT_FILE_BYTES = 5 * 1024 * 1024
export const MAX_IMPORT_ROWS = 5_000
export const MAX_IMPORT_COLUMNS = 100
export const MAX_IMPORT_TEXT_LENGTH = 2_000

export class UnsupportedSpreadsheetError extends Error {}

/** Throws a user-readable error when the sheet is larger than the server will accept. First row = header. */
export function ensureWithinImportLimits(rows: SpreadsheetRows): void {
  const columnCount = rows.reduce((max, row) => Math.max(max, row.length), 0)
  if (columnCount > MAX_IMPORT_COLUMNS) {
    throw new UnsupportedSpreadsheetError(i18n.t('spreadsheetFiles.tooManyColumns', { max: MAX_IMPORT_COLUMNS }))
  }
  if (rows.length - 1 > MAX_IMPORT_ROWS) {
    throw new UnsupportedSpreadsheetError(i18n.t('spreadsheetFiles.tooManyRows', { max: MAX_IMPORT_ROWS }))
  }
  const tooLong = rows.some((row) => row.some((value) => (cellToText(value) ?? '').length > MAX_IMPORT_TEXT_LENGTH))
  if (tooLong) {
    throw new UnsupportedSpreadsheetError(i18n.t('spreadsheetFiles.textTooLong', { max: MAX_IMPORT_TEXT_LENGTH }))
  }
}

function extensionOf(name: string): string {
  const dot = name.lastIndexOf('.')
  return dot === -1 ? '' : name.slice(dot).toLowerCase()
}

/** Reads the first sheet (xlsx) or the whole file (csv) as rows of cell values. */
export async function readSpreadsheetRows(file: File): Promise<SpreadsheetRows> {
  const extension = extensionOf(file.name)

  if (file.size > MAX_IMPORT_FILE_BYTES) {
    throw new UnsupportedSpreadsheetError(
      i18n.t('spreadsheetFiles.fileTooLarge', { max: MAX_IMPORT_FILE_BYTES / 1024 / 1024 }),
    )
  }

  if (extension === '.csv') {
    const rows = parseCsv(await file.text())
    ensureWithinImportLimits(rows)
    return rows
  }

  if (extension === '.xlsx') {
    const { readSheet } = await import('read-excel-file/browser')
    const rows = (await readSheet(file)) as SpreadsheetRows
    ensureWithinImportLimits(rows)
    return rows
  }

  throw new UnsupportedSpreadsheetError(
    extension === '.xls'
      ? i18n.t('spreadsheetFiles.oldXlsFormat')
      : i18n.t('spreadsheetFiles.unsupportedFormat'),
  )
}

/** Writes rows (first row = header) as a downloadable .xlsx file. Cells are plain text, never formulas. */
export async function downloadXlsx(rows: string[][], fileName: string, sheetName: string): Promise<void> {
  const { default: writeExcelFile } = await import('write-excel-file/browser')
  await writeExcelFile(rows, { sheet: sheetName }).toFile(fileName)
}

/** Cell value → text shown in the table. */
export function cellToText(value: string | number | boolean | Date | null | undefined): string | null {
  if (value === null || value === undefined) return null
  if (value instanceof Date) return value.toISOString().slice(0, 10)
  return String(value)
}

// Minimal RFC 4180 parser: quoted fields, "" escapes, CRLF/LF, delimiter guessed from the header line.
export function parseCsv(text: string): SpreadsheetRows {
  const source = text.replace(/^\uFEFF/, '')
  const firstLine = source.split(/\r?\n/, 1)[0] ?? ''
  const delimiter = [';', '\t', ','].reduce((best, candidate) =>
    firstLine.split(candidate).length > firstLine.split(best).length ? candidate : best,
  )

  const rows: SpreadsheetRows = []
  let row: string[] = []
  let field = ''
  let inQuotes = false

  for (let i = 0; i < source.length; i++) {
    const char = source[i]
    if (inQuotes) {
      if (char === '"' && source[i + 1] === '"') {
        field += '"'
        i++
      } else if (char === '"') {
        inQuotes = false
      } else {
        field += char
      }
    } else if (char === '"') {
      inQuotes = true
    } else if (char === delimiter) {
      row.push(field)
      field = ''
    } else if (char === '\n' || char === '\r') {
      if (char === '\r' && source[i + 1] === '\n') i++
      row.push(field)
      rows.push(row)
      row = []
      field = ''
    } else {
      field += char
    }
  }
  if (field !== '' || row.length > 0) {
    row.push(field)
    rows.push(row)
  }
  return rows
}
