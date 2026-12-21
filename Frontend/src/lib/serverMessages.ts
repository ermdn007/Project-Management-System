import i18n from '../i18n'
import { PRIORITY_LABEL_KEYS, type Priority } from '../features/tasks/types'

// The backend stores notifications, activity log entries and recycle-bin labels as
// Turkish text built from a fixed set of sentence templates (see Backend/Modules/**).
// Rather than changing existing database rows, this module matches the stored Turkish
// sentence against the tr templates in i18n/locales/tr/serverMessages.json and renders
// the English side of the same template, passing the captured values through unchanged
// (except fixed fragments, role display names and priority enum names).

interface Bundle {
  messages: Record<string, string>
  changes: Record<string, string>
  fragments: Record<string, string>
}

interface CompiledTemplate {
  key: string
  regex: RegExp
  names: string[]
  fixedLength: number
}

const VARIABLE = /\{\{\s*(\w+)\s*\}\}/g

// Stored role display names (Backend/Modules/Auth/RoleDisplay.cs) -> existing roles.* keys.
const ROLE_KEYS: Record<string, string> = {
  Admin: 'roles.admin',
  'Tam Yetki': 'roles.fullAccess',
  'Çalışma Yetkisi': 'roles.workAccess',
  'Ziyaretçi': 'roles.visitor',
}

function escapeRegExp(value: string): string {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
}

function compileTemplate(key: string, template: string): CompiledTemplate {
  const names: string[] = []
  let pattern = '^'
  let lastIndex = 0
  for (const match of template.matchAll(VARIABLE)) {
    const index = match.index ?? 0
    pattern += escapeRegExp(template.slice(lastIndex, index))
    const name = match[1]
    names.push(name)
    // Suffix variables are optional (empty string); everything else must capture something.
    pattern += `(?<${name}>${name.endsWith('Suffix') ? '.*?' : '.+?'})`
    lastIndex = index + match[0].length
  }
  pattern += escapeRegExp(template.slice(lastIndex)) + '$'
  return { key, regex: new RegExp(pattern, 's'), names, fixedLength: template.replace(VARIABLE, '').length }
}

function compileMap(map: Record<string, string>): CompiledTemplate[] {
  return Object.entries(map)
    .map(([key, template]) => compileTemplate(key, template))
    .sort((a, b) => b.fixedLength - a.fixedLength)
}

let compiledBundle: Bundle | undefined
let messageTemplates: CompiledTemplate[] = []
let changeTemplates: CompiledTemplate[] = []
let fragmentByTrValue = new Map<string, string>()

function ensureCompiled(bundle: Bundle) {
  if (compiledBundle === bundle) return
  compiledBundle = bundle
  messageTemplates = compileMap(bundle.messages)
  changeTemplates = compileMap(bundle.changes)
  fragmentByTrValue = new Map(Object.entries(bundle.fragments).map(([key, trValue]) => [trValue, key]))
}

function translateChanges(value: string): string {
  return value
    .split('; ')
    .map((part) => renderWithTemplates(part, changeTemplates, 'changes'))
    .join('; ')
}

function translateValue(name: string, value: string): string {
  if (name === 'changes') return translateChanges(value)
  if (value === '') return value

  const fragmentKey = fragmentByTrValue.get(value)
  if (fragmentKey) return i18n.t(`serverMessages.fragments.${fragmentKey}`)

  if (Object.prototype.hasOwnProperty.call(ROLE_KEYS, value)) return i18n.t(ROLE_KEYS[value])
  if (Object.prototype.hasOwnProperty.call(PRIORITY_LABEL_KEYS, value)) {
    return i18n.t(PRIORITY_LABEL_KEYS[value as Priority])
  }
  return value
}

function renderWithTemplates(
  message: string,
  templates: CompiledTemplate[],
  section: 'messages' | 'changes',
): string {
  for (const template of templates) {
    const match = template.regex.exec(message)
    if (!match) continue
    const args: Record<string, string> = {}
    for (const name of template.names) {
      args[name] = translateValue(name, match.groups?.[name] ?? '')
    }
    return i18n.t(`serverMessages.${section}.${template.key}`, args)
  }
  return message
}

export function translateServerMessage(message: string): string {
  // The stored text already is Turkish, so there is nothing to translate.
  if (i18n.language === 'tr') return message

  const bundle = i18n.getResource('tr', 'translation', 'serverMessages') as Bundle | undefined
  if (!bundle) return message
  ensureCompiled(bundle)
  return renderWithTemplates(message, messageTemplates, 'messages')
}
