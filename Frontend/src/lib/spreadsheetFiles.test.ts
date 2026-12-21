import { describe, expect, it } from 'vitest'
import {
  MAX_IMPORT_COLUMNS,
  MAX_IMPORT_FILE_BYTES,
  MAX_IMPORT_ROWS,
  MAX_IMPORT_TEXT_LENGTH,
  UnsupportedSpreadsheetError,
  cellToText,
  ensureWithinImportLimits,
  parseCsv,
  readSpreadsheetRows,
} from './spreadsheetFiles'

describe('parseCsv', () => {
  it('splits on commas and handles CRLF and LF', () => {
    expect(parseCsv('a,b\r\n1,2\n3,4')).toEqual([['a', 'b'], ['1', '2'], ['3', '4']])
  })

  it('guesses the semicolon delimiter used by Turkish Excel', () => {
    expect(parseCsv('Ad;Not\nAli;5')).toEqual([['Ad', 'Not'], ['Ali', '5']])
  })

  it('guesses tab as the delimiter', () => {
    expect(parseCsv('a\tb\n1\t2')).toEqual([['a', 'b'], ['1', '2']])
  })

  it('keeps delimiters, doubled quotes and newlines inside quoted fields', () => {
    expect(parseCsv('a;b\n"x;y";"say ""hi"""\n"two\nlines";z')).toEqual([
      ['a', 'b'],
      ['x;y', 'say "hi"'],
      ['two\nlines', 'z'],
    ])
  })

  it('strips a UTF-8 byte order mark and keeps Turkish letters', () => {
    expect(parseCsv('\uFEFFÇağlar;Şule')).toEqual([['Çağlar', 'Şule']])
  })

  it('keeps empty fields and does not invent a trailing row', () => {
    expect(parseCsv('a,b,c\n1,,3\n')).toEqual([['a', 'b', 'c'], ['1', '', '3']])
  })

  it('returns no rows for an empty file', () => {
    expect(parseCsv('')).toEqual([])
  })

  it('keeps formula-looking text as plain text', () => {
    expect(parseCsv('x\n=1+1')).toEqual([['x'], ['=1+1']])
  })
})

describe('cellToText', () => {
  it('converts values to text', () => {
    expect(cellToText(null)).toBeNull()
    expect(cellToText(undefined)).toBeNull()
    expect(cellToText(42)).toBe('42')
    expect(cellToText(false)).toBe('false')
    expect(cellToText(new Date('2026-12-21T10:00:00Z'))).toBe('2026-12-21')
  })
})

describe('ensureWithinImportLimits', () => {
  it('accepts a sheet exactly at the limits', () => {
    const header = Array.from({ length: MAX_IMPORT_COLUMNS }, (_, i) => `K${i}`)
    const rows = [header, ...Array.from({ length: MAX_IMPORT_ROWS }, () => header.map(() => 'v'))]
    expect(() => ensureWithinImportLimits(rows)).not.toThrow()
  })

  it('rejects too many rows, columns or too long text', () => {
    const tooManyRows = [['a'], ...Array.from({ length: MAX_IMPORT_ROWS + 1 }, () => ['v'])]
    const tooManyColumns = [Array.from({ length: MAX_IMPORT_COLUMNS + 1 }, () => 'k')]
    const tooLong = [['a'], ['x'.repeat(MAX_IMPORT_TEXT_LENGTH + 1)]]
    for (const rows of [tooManyRows, tooManyColumns, tooLong]) {
      expect(() => ensureWithinImportLimits(rows)).toThrow(UnsupportedSpreadsheetError)
    }
  })
})

describe('readSpreadsheetRows', () => {
  it('reads a csv file', async () => {
    const file = new File(['Ad;Not\nAli;5'], 'liste.csv')
    expect(await readSpreadsheetRows(file)).toEqual([['Ad', 'Not'], ['Ali', '5']])
  })

  it('rejects the old .xls format with a hint to save as .xlsx', async () => {
    const error = await readSpreadsheetRows(new File(['x'], 'eski.xls')).catch((e: unknown) => e)
    expect(error).toBeInstanceOf(UnsupportedSpreadsheetError)
    expect((error as Error).message).toContain('.xlsx')
  })

  it('rejects other extensions and files over the size limit', async () => {
    await expect(readSpreadsheetRows(new File(['x'], 'sayfa.html'))).rejects.toBeInstanceOf(UnsupportedSpreadsheetError)
    const big = new File([new Uint8Array(MAX_IMPORT_FILE_BYTES + 1)], 'buyuk.csv')
    await expect(readSpreadsheetRows(big)).rejects.toBeInstanceOf(UnsupportedSpreadsheetError)
  })
})
