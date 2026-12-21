import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { createPortal } from 'react-dom'
import { useTranslation } from 'react-i18next'
import ColorPicker from './ColorPicker'

interface Props {
  currentColor: string | null
  canPaste: boolean
  onCopy: () => void
  onPaste: () => void
  onColorSelect: (color: string | null) => void
  onDelete: () => void
  onCreateSubTable?: () => void
}

const PANEL_WIDTH = 160

export default function RowColumnMenu({
  currentColor,
  canPaste,
  onCopy,
  onPaste,
  onColorSelect,
  onDelete,
  onCreateSubTable,
}: Props) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const [showColorPicker, setShowColorPicker] = useState(false)
  const [position, setPosition] = useState<{ top: number; left: number } | null>(null)
  const buttonRef = useRef<HTMLButtonElement>(null)
  const panelRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) return

    function handleClickOutside(event: MouseEvent) {
      const target = event.target as Node
      if (
        buttonRef.current && !buttonRef.current.contains(target) &&
        (!panelRef.current || !panelRef.current.contains(target))
      ) {
        close()
      }
    }
    function handleScroll() {
      close()
    }
    document.addEventListener('mousedown', handleClickOutside)
    window.addEventListener('scroll', handleScroll, true)
    return () => {
      document.removeEventListener('mousedown', handleClickOutside)
      window.removeEventListener('scroll', handleScroll, true)
    }
  }, [open])

  function close() {
    setOpen(false)
    setShowColorPicker(false)
  }

  function handleToggle() {
    if (!open && buttonRef.current) {
      const rect = buttonRef.current.getBoundingClientRect()
      setPosition({ top: rect.bottom + 4, left: Math.max(4, rect.right - PANEL_WIDTH) })
    }
    setOpen((prev) => !prev)
  }

  // Keeps the popover fully inside the viewport no matter where its trigger sits or how
  // its content changes size (color picker, "Alt Tablo Oluştur", etc.) — flips above the
  // button when there isn't room below, and clamps both axes to the screen edges.
  useLayoutEffect(() => {
    if (!open) return

    function reposition() {
      if (!panelRef.current || !buttonRef.current) return
      const margin = 8
      const buttonRect = buttonRef.current.getBoundingClientRect()
      const panelRect = panelRef.current.getBoundingClientRect()

      let top = buttonRect.bottom + 4
      if (top + panelRect.height > window.innerHeight - margin) {
        const aboveTop = buttonRect.top - panelRect.height - 4
        top = aboveTop >= margin ? aboveTop : Math.max(margin, window.innerHeight - panelRect.height - margin)
      }

      let left = Math.max(margin, buttonRect.right - PANEL_WIDTH)
      if (left + PANEL_WIDTH > window.innerWidth - margin) {
        left = Math.max(margin, window.innerWidth - PANEL_WIDTH - margin)
      }

      setPosition((prev) => (prev && prev.top === top && prev.left === left ? prev : { top, left }))
    }

    reposition()
    window.addEventListener('resize', reposition)

    const observer = panelRef.current ? new ResizeObserver(reposition) : null
    if (panelRef.current && observer) observer.observe(panelRef.current)

    return () => {
      window.removeEventListener('resize', reposition)
      observer?.disconnect()
    }
  }, [open])

  return (
    <>
      <button
        ref={buttonRef}
        type="button"
        onClick={handleToggle}
        className="rounded px-1 leading-none text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:text-gray-500 dark:hover:bg-gray-800 dark:hover:text-gray-300"
        title={t('customTableMenu.options')}
      >
        ⋮
      </button>
      {open &&
        position &&
        createPortal(
          <div
            ref={panelRef}
            style={{ position: 'fixed', top: position.top, left: position.left, width: PANEL_WIDTH }}
            className="z-50 rounded-md border border-gray-200 bg-white shadow-lg dark:border-gray-700 dark:bg-gray-800"
          >
            <button
              type="button"
              onClick={() => {
                onCopy()
                close()
              }}
              className="block w-full px-3 py-1.5 text-left text-xs text-gray-900 hover:bg-gray-50 dark:text-gray-100 dark:hover:bg-gray-700"
            >
              {t('customTableMenu.copy')}
            </button>
            <button
              type="button"
              disabled={!canPaste}
              onClick={() => {
                onPaste()
                close()
              }}
              className="block w-full px-3 py-1.5 text-left text-xs text-gray-900 hover:bg-gray-50 disabled:cursor-not-allowed disabled:text-gray-300 disabled:hover:bg-transparent dark:text-gray-100 dark:hover:bg-gray-700 dark:disabled:text-gray-600"
            >
              {t('customTableMenu.paste')}
            </button>
            <button
              type="button"
              onClick={() => setShowColorPicker((prev) => !prev)}
              className="block w-full px-3 py-1.5 text-left text-xs text-gray-900 hover:bg-gray-50 dark:text-gray-100 dark:hover:bg-gray-700"
            >
              {t('customTableMenu.color')}
            </button>
            {showColorPicker && (
              <ColorPicker
                currentColor={currentColor}
                onSelect={(color) => {
                  onColorSelect(color)
                  close()
                }}
              />
            )}
            {onCreateSubTable && (
              <button
                type="button"
                onClick={() => {
                  onCreateSubTable()
                  close()
                }}
                className="block w-full border-t border-gray-100 px-3 py-1.5 text-left text-xs text-gray-900 hover:bg-gray-50 dark:border-gray-700 dark:text-gray-100 dark:hover:bg-gray-700"
              >
                {t('customTableMenu.createSubTable')}
              </button>
            )}
            <div className="border-t border-gray-100 dark:border-gray-700">
              <button
                type="button"
                onClick={() => {
                  onDelete()
                  close()
                }}
                className="block w-full px-3 py-1.5 text-left text-xs text-red-600 hover:bg-red-50 dark:text-red-400 dark:hover:bg-red-950/40"
              >
                {t('common.delete')}
              </button>
            </div>
          </div>,
          document.body,
        )}
    </>
  )
}
