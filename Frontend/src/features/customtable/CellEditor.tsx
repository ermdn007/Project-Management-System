import { useRef, useState, type ChangeEvent, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useTheme } from '../../context/ThemeContext'
import { paletteSwatch, paletteVivid } from '../../lib/colorAdapt'
import type { Tag } from '../tags/types'

interface Props {
  value: string | null
  tags: Tag[]
  allTags: Tag[]
  canEdit: boolean
  onCommitValue: (value: string) => void
  onAddTag: (name: string) => void | Promise<void>
  onRemoveTag: (tagId: number) => void | Promise<void>
}

const MAX_SUGGESTIONS = 6

function normalizeTagName(raw: string) {
  const trimmed = raw.trim()
  return trimmed.startsWith('@') ? trimmed : `@${trimmed}`
}

// Detects an in-progress "@word" mention ending at the cursor, e.g. typing "iş @dir"
// with the cursor right after "dir" resolves to "dir" — the trigger for the tag dropdown.
function detectMention(text: string, cursor: number) {
  const uptoCursor = text.slice(0, cursor)
  const match = uptoCursor.match(/@([^\s@]*)$/)
  return match ? match[1] : null
}

export default function CellEditor({ value, tags, allTags, canEdit, onCommitValue, onAddTag, onRemoveTag }: Props) {
  const { t } = useTranslation()
  const { mode } = useTheme()
  const isDark = mode === 'dark'
  const [draft, setDraft] = useState(value ?? '')
  const [mentionQuery, setMentionQuery] = useState<string | null>(null)
  const inputRef = useRef<HTMLInputElement>(null)

  const queryLower = (mentionQuery ?? '').replace(/^@/, '').toLowerCase()
  const suggestions =
    mentionQuery === null
      ? []
      : allTags
          .filter((t) => !tags.some((ct) => ct.id === t.id))
          .filter((t) => !queryLower || t.name.toLowerCase().includes(queryLower))
          .slice(0, MAX_SUGGESTIONS)
  const canCreateNew =
    mentionQuery !== null &&
    mentionQuery.trim().length > 0 &&
    !allTags.some((t) => t.name.toLowerCase() === normalizeTagName(mentionQuery).toLowerCase())

  function handleChange(e: ChangeEvent<HTMLInputElement>) {
    const text = e.target.value
    setDraft(text)
    setMentionQuery(detectMention(text, e.target.selectionStart ?? text.length))
  }

  // Removes the "@query" trigger text from the draft and adds the tag, keeping the rest
  // of the cell's free text intact and leaving the cursor where the mention used to be.
  function resolveMention(tagName: string) {
    const input = inputRef.current
    const cursor = input?.selectionStart ?? draft.length
    const uptoCursor = draft.slice(0, cursor)
    const idx = uptoCursor.lastIndexOf('@')
    if (idx === -1) return

    const newValue = draft.slice(0, idx) + draft.slice(cursor)
    setDraft(newValue)
    setMentionQuery(null)
    onAddTag(tagName)

    requestAnimationFrame(() => {
      input?.focus()
      input?.setSelectionRange(idx, idx)
    })
  }

  function handleKeyDown(e: KeyboardEvent<HTMLInputElement>) {
    if (mentionQuery === null) return
    if (e.key === 'Enter') {
      e.preventDefault()
      if (mentionQuery.trim().length === 0) return
      resolveMention(suggestions[0]?.name ?? mentionQuery)
      return
    }
    if (e.key === 'Escape') {
      setMentionQuery(null)
    }
  }

  function handleBlur() {
    setMentionQuery(null)
    if (draft !== (value ?? '')) {
      onCommitValue(draft)
    }
  }

  return (
    <div className="relative">
      <input
        ref={inputRef}
        value={draft}
        readOnly={!canEdit}
        onChange={canEdit ? handleChange : undefined}
        onKeyDown={canEdit ? handleKeyDown : undefined}
        onBlur={canEdit ? handleBlur : undefined}
        className="w-full min-w-0 rounded border border-transparent bg-transparent px-1 py-1 text-sm hover:border-gray-300 focus:border-gray-500 focus:outline-none read-only:hover:border-transparent dark:text-gray-100 dark:hover:border-gray-600"
      />

      {mentionQuery !== null && (suggestions.length > 0 || canCreateNew) && (
        <div className="absolute left-0 top-full z-30 mt-1 w-48 space-y-0.5 rounded-md border border-gray-200 bg-white p-1 shadow-lg dark:border-gray-700 dark:bg-gray-800">
          {suggestions.map((tag) => (
            <button
              key={tag.id}
              type="button"
              onMouseDown={(e) => e.preventDefault()}
              onClick={() => resolveMention(tag.name)}
              className="flex w-full items-center gap-1.5 rounded px-1.5 py-1 text-left text-xs hover:bg-gray-50 dark:hover:bg-gray-700"
            >
              <span
                className="h-2.5 w-2.5 shrink-0 rounded-full"
                style={{ backgroundColor: paletteVivid(tag.color ?? '#e5e7eb', isDark) }}
              />
              <span className="truncate text-gray-800 dark:text-gray-100">{tag.name}</span>
            </button>
          ))}
          {canCreateNew && (
            <button
              type="button"
              onMouseDown={(e) => e.preventDefault()}
              onClick={() => resolveMention(mentionQuery)}
              className="block w-full rounded px-1.5 py-1 text-left text-xs text-[var(--accent-600)] hover:bg-gray-50 dark:hover:bg-gray-700"
            >
              {t('cellEditor.createTag', { name: normalizeTagName(mentionQuery) })}
            </button>
          )}
        </div>
      )}

      {tags.length > 0 && (
        <div className="flex flex-wrap items-center gap-1 px-1 pb-0.5 pt-0.5">
          {tags.map((tag) => (
            <span
              key={tag.id}
              className="inline-flex items-center gap-1 rounded-full px-1.5 py-0.5 text-[10px] font-medium text-gray-800"
              style={paletteSwatch(tag.color ?? '#e5e7eb', isDark)}
            >
              {tag.name}
              {canEdit && (
                <button
                  type="button"
                  onClick={() => onRemoveTag(tag.id)}
                  className="leading-none hover:text-red-700"
                  title={t('cellEditor.removeTag')}
                >
                  ×
                </button>
              )}
            </span>
          ))}
        </div>
      )}
    </div>
  )
}
