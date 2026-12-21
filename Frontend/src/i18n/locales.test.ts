import { describe, expect, it } from 'vitest'

type Tree = { [key: string]: string | Tree }

function load(files: Record<string, { default: Tree }>) {
  return Object.fromEntries(Object.entries(files).map(([path, file]) => [path.split('/').pop()!, file.default]))
}
const en = load(import.meta.glob('./locales/en/*.json', { eager: true }))
const tr = load(import.meta.glob('./locales/tr/*.json', { eager: true }))

function flatten(tree: Tree, prefix = ''): Record<string, string> {
  return Object.entries(tree).reduce<Record<string, string>>((out, [key, value]) => {
    const path = prefix ? `${prefix}.${key}` : key
    return typeof value === 'string' ? { ...out, [path]: value } : { ...out, ...flatten(value, path) }
  }, {})
}
const variables = (text: string) => (text.match(/\{\{\s*\w+\s*\}\}/g) ?? []).map((v) => v.replace(/\s/g, '')).sort()

describe('locale files', () => {
  it('has the same files in English and Turkish', () => {
    expect(Object.keys(tr).sort()).toEqual(Object.keys(en).sort())
  })

  for (const file of Object.keys(en)) {
    const enFlat = flatten(en[file])
    const trFlat = flatten(tr[file] ?? {})

    it(`${file}: same keys in both languages`, () => {
      expect(Object.keys(trFlat).sort()).toEqual(Object.keys(enFlat).sort())
    })

    it(`${file}: same {{variables}} in every pair, no empty text`, () => {
      for (const key of Object.keys(enFlat)) {
        expect(enFlat[key].trim(), `${file} en ${key} is empty`).not.toBe('')
        expect(trFlat[key]?.trim(), `${file} tr ${key} is empty`).not.toBe('')
        expect(variables(trFlat[key] ?? ''), `${file} ${key} variables`).toEqual(variables(enFlat[key]))
      }
    })
  }

  it('does not repeat a top-level key across files', () => {
    const tops = Object.values(en).flatMap((tree) => Object.keys(tree))
    expect(new Set(tops).size).toBe(tops.length)
  })
})
