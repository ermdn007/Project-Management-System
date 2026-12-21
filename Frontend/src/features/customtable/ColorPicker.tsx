import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { COLOR_PALETTE, QUICK_COLORS } from './types'

interface Props {
  currentColor: string | null
  onSelect: (color: string | null) => void
}

function Swatch({ hex, name, selected, onClick }: { hex: string; name: string; selected: boolean; onClick: () => void }) {
  return (
    <button
      type="button"
      title={name}
      onClick={onClick}
      className="h-5 w-5 rounded-full border-2"
      style={{ backgroundColor: hex, borderColor: selected ? '#111827' : 'transparent' }}
    />
  )
}

export default function ColorPicker({ currentColor, onSelect }: Props) {
  const { t } = useTranslation()
  const [showAll, setShowAll] = useState(false)

  return (
    <div className="space-y-2 p-2">
      <div className="flex items-center gap-1.5">
        {QUICK_COLORS.map((color) => (
          <Swatch
            key={color.hex}
            hex={color.hex}
            name={t(color.labelKey)}
            selected={currentColor === color.hex}
            onClick={() => onSelect(color.hex)}
          />
        ))}
        <button
          type="button"
          onClick={() => setShowAll((prev) => !prev)}
          className="text-xs text-gray-500 hover:underline dark:text-gray-400"
        >
          {showAll ? t('colorPicker.hide') : t('colorPicker.moreColors')}
        </button>
      </div>

      {showAll && (
        <div className="grid grid-cols-5 gap-1.5">
          {COLOR_PALETTE.map((color) => (
            <Swatch
              key={color.hex}
              hex={color.hex}
              name={t(color.labelKey)}
              selected={currentColor === color.hex}
              onClick={() => onSelect(color.hex)}
            />
          ))}
        </div>
      )}

      <button
        type="button"
        onClick={() => onSelect(null)}
        className="text-xs text-red-600 hover:underline dark:text-red-400"
      >
        {t('colorPicker.removeColor')}
      </button>
    </div>
  )
}
