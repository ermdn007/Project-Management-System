import { useTranslation } from 'react-i18next'

interface Props {
  label: string
  values: string[]
  onChange: (values: string[]) => void
  placeholder?: string
  inputType: 'tel' | 'email'
  addLabel: string
}

export default function StringListField({ label, values, onChange, placeholder, inputType, addLabel }: Props) {
  const { t } = useTranslation()
  function handleItemChange(index: number, value: string) {
    onChange(values.map((v, i) => (i === index ? value : v)))
  }

  function handleRemove(index: number) {
    onChange(values.filter((_, i) => i !== index))
  }

  function handleAdd() {
    onChange([...values, ''])
  }

  return (
    <div className="space-y-2">
      <label className="text-xs font-medium text-gray-600 dark:text-gray-400">{label}</label>
      <div className="space-y-2">
        {values.map((value, index) => (
          <div key={index} className="flex items-center gap-2">
            <input
              type={inputType}
              value={value}
              placeholder={placeholder}
              onChange={(e) => handleItemChange(index, e.target.value)}
              className="flex-1 rounded-md border border-gray-300 px-2 py-1.5 text-sm focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            />
            <button
              type="button"
              onClick={() => handleRemove(index)}
              title={t('profile.removeItem')}
              className="rounded px-1.5 py-0.5 text-sm text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:text-gray-500 dark:hover:bg-gray-800 dark:hover:text-gray-300"
            >
              ×
            </button>
          </div>
        ))}
      </div>
      <button
        type="button"
        onClick={handleAdd}
        className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
      >
        {addLabel}
      </button>
    </div>
  )
}
