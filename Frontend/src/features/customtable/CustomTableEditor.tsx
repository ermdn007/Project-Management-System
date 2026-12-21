import { Fragment, useEffect, useRef, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import ConfirmDialog from '../../components/ConfirmDialog'
import { useTheme } from '../../context/ThemeContext'
import {
  IMPORT_ACCEPT,
  UnsupportedSpreadsheetError,
  cellToText,
  downloadXlsx,
  readSpreadsheetRows,
} from '../../lib/spreadsheetFiles'
import { paletteSwatch } from '../../lib/colorAdapt'
import * as tagsApi from '../tags/tagsApi'
import type { Tag } from '../tags/types'
import * as customTableApi from './customTableApi'
import RowColumnMenu from './RowColumnMenu'
import ColorPicker from './ColorPicker'
import CellEditor from './CellEditor'
import { useTableUndo } from './TableUndoContext'
import type { Cell, Column, CustomTable, Row } from './types'

interface Props {
  taskId: number
  canEdit: boolean
  /** Column rename is a structural change: Admin/Tam Yetki always, everyone else only
   *  when granted the Tam Yetki tier specifically on this task via "Yetkilendir". */
  canRenameColumns: boolean
  rowId?: number
  parentKey?: string
  onDeleted?: () => void
  /** When set (sub-tables only), editing follows the parent table instead of its own toggle. */
  parentIsEditing?: boolean
}

interface Clipboard {
  type: 'column' | 'row'
  values: Cell[]
}

const EMPTY_CELL: Cell = { value: null, color: null, tags: [] }

function cloneTable(table: CustomTable): CustomTable {
  return JSON.parse(JSON.stringify(table)) as CustomTable
}

export default function CustomTableEditor({
  taskId,
  canEdit,
  canRenameColumns,
  rowId,
  parentKey,
  onDeleted,
  parentIsEditing,
}: Props) {
  const { t } = useTranslation()
  const isSubTable = rowId !== undefined
  const undoKey = isSubTable ? `row:${rowId}` : `task:${taskId}`
  const { mode } = useTheme()
  const isDark = mode === 'dark'
  const { pushSnapshot: pushSnapshotEntry, pushSubTableCreated, pushSubTableDeleted, registerTable } = useTableUndo()
  const [table, setTable] = useState<CustomTable | null>(null)
  const [loading, setLoading] = useState(true)
  const [allTags, setAllTags] = useState<Tag[]>([])
  const [localIsEditing, setLocalIsEditing] = useState(false)
  const isEditing = isSubTable ? (parentIsEditing ?? false) : localIsEditing
  const [newColumnName, setNewColumnName] = useState('')
  const [clipboard, setClipboard] = useState<Clipboard | null>(null)
  const [cellColorPicker, setCellColorPicker] = useState<{ rowId: number; columnId: number } | null>(null)
  const [expandedSubTables, setExpandedSubTables] = useState<Set<number>>(new Set())
  const [confirmDeleteTable, setConfirmDeleteTable] = useState(false)
  const [confirmDeleteSubTable, setConfirmDeleteSubTable] = useState(false)
  const [pendingImportFile, setPendingImportFile] = useState<File | null>(null)
  const [importError, setImportError] = useState<string | null>(null)
  const [importing, setImporting] = useState(false)
  const draggedColumnId = useRef<number | null>(null)
  const draggedRowId = useRef<number | null>(null)
  const importFileInputRef = useRef<HTMLInputElement>(null)

  useEffect(() => {
    const request = isSubTable ? customTableApi.getSubTable(taskId, rowId) : customTableApi.getTable(taskId)
    request.then((res) => setTable(res.data)).finally(() => setLoading(false))
  }, [taskId, rowId, isSubTable])

  useEffect(() => {
    if (!canEdit) return
    tagsApi.getAllTags().then((res) => setAllTags(res.data))
  }, [canEdit])

  useEffect(
    () => registerTable(undoKey, { refresh: setTable, setRowSubTableFlag: handleRowSubTableFlag }),
    [undoKey, registerTable],
  )

  useEffect(() => {
    if (!cellColorPicker) return
    function handleClick(event: MouseEvent) {
      const target = event.target as HTMLElement
      if (!target.closest('.cell-color-popover')) {
        setCellColorPicker(null)
      }
    }
    document.addEventListener('mousedown', handleClick)
    return () => document.removeEventListener('mousedown', handleClick)
  }, [cellColorPicker])

  function pushSnapshot() {
    if (table) {
      pushSnapshotEntry(undoKey, taskId, rowId, cloneTable(table))
    }
  }

  function handleRowSubTableFlag(id: number, hasSubTable: boolean) {
    setTable((prev) =>
      prev ? { ...prev, rows: prev.rows.map((r) => (r.id === id ? { ...r, hasSubTable } : r)) } : prev,
    )
    setExpandedSubTables((prev) => {
      const next = new Set(prev)
      if (hasSubTable) {
        next.add(id)
      } else {
        next.delete(id)
      }
      return next
    })
  }

  function toggleSubTable(id: number) {
    setExpandedSubTables((prev) => {
      const next = new Set(prev)
      if (next.has(id)) {
        next.delete(id)
      } else {
        next.add(id)
      }
      return next
    })
  }

  async function handleRenameTable(name: string | null) {
    if (!table || !canEdit) return
    if (isSubTable) {
      await customTableApi.setSubTableName(taskId, rowId, name)
    } else {
      await customTableApi.setTableName(taskId, name)
    }
    setTable({ ...table, name })
  }

  async function handleCreateSubTable(row: Row) {
    if (!table || !canEdit || !isEditing) return
    await customTableApi.createSubTable(taskId, row.id)
    setTable({
      ...table,
      rows: table.rows.map((r) => (r.id === row.id ? { ...r, hasSubTable: true } : r)),
    })
    setExpandedSubTables((prev) => new Set(prev).add(row.id))
    pushSubTableCreated(taskId, row.id, undoKey)
  }

  async function handleDeleteSubTable() {
    if (!isSubTable || !table || !parentKey || !canEdit || !isEditing) return
    pushSubTableDeleted(taskId, rowId, parentKey, cloneTable(table))
    await customTableApi.deleteSubTable(taskId, rowId)
    onDeleted?.()
  }

  async function handleDeleteTable() {
    if (isSubTable || !table || !canEdit || !isEditing) return
    pushSnapshot()
    await customTableApi.deleteTable(taskId)
    setTable({ ...table, columns: [], rows: [] })
  }

  async function handleExportExcel() {
    if (!table || isSubTable) return
    const header = table.columns.map((c) => c.name)
    const rows = table.rows.map((row) => table.columns.map((c) => row.cells[c.id]?.value ?? ''))
    const fileName = `${table.name || 'tablo'}.xlsx`
    await downloadXlsx([header, ...rows], fileName, t('customTable.exportSheetName'))
    await customTableApi.logExport(taskId, fileName)
  }

  async function handleImportExcel() {
    if (!table || isSubTable || !canEdit || !isEditing || !pendingImportFile) return
    setImporting(true)
    try {
      const sheetRows = await readSpreadsheetRows(pendingImportFile)
      const [headerRow, ...dataRows] = sheetRows
      if (!headerRow || headerRow.length === 0) return

      const columnNames = headerRow.map((value, i) => cellToText(value)?.trim() || t('customTable.defaultColumnName', { n: i + 1 }))
      const rows = dataRows
        .filter((row) => row.some((value) => (cellToText(value) ?? '').trim() !== ''))
        .map((row) => columnNames.map((_, i) => cellToText(row[i]) || null))

      pushSnapshot()
      const { data } = await customTableApi.importTable(taskId, pendingImportFile.name, columnNames, rows)
      setTable(data)
    } catch (error) {
      setImportError(
        error instanceof UnsupportedSpreadsheetError
          ? error.message
          : t('customTable.importFailed'),
      )
    } finally {
      setImporting(false)
      setPendingImportFile(null)
    }
  }

  async function handleAddColumn(event: FormEvent) {
    event.preventDefault()
    if (!table || !canEdit || !isEditing) return

    pushSnapshot()
    const { data } = isSubTable
      ? await customTableApi.addSubTableColumn(taskId, rowId, newColumnName.trim())
      : await customTableApi.addColumn(taskId, newColumnName.trim())
    setTable({ ...table, columns: [...table.columns, data] })
    setNewColumnName('')
  }

  async function handleRenameColumn(columnId: number, name: string) {
    if (!table || !canEdit || !isEditing || !canRenameColumns) return
    pushSnapshot()
    await customTableApi.renameColumn(taskId, columnId, name)
    setTable({
      ...table,
      columns: table.columns.map((c) => (c.id === columnId ? { ...c, name } : c)),
    })
  }

  async function handleDeleteColumn(columnId: number) {
    if (!table || !canEdit || !isEditing) return
    pushSnapshot()
    await customTableApi.deleteColumn(taskId, columnId)
    setTable({
      ...table,
      columns: table.columns.filter((c) => c.id !== columnId),
      rows: table.rows.map((r) => {
        const cells = { ...r.cells }
        delete cells[columnId]
        return { ...r, cells }
      }),
    })
  }

  async function handleAddRow() {
    if (!table || !canEdit || !isEditing) return
    pushSnapshot()
    const { data } = isSubTable
      ? await customTableApi.addSubTableRow(taskId, rowId)
      : await customTableApi.addRow(taskId)
    setTable({ ...table, rows: [...table.rows, data] })
  }

  async function handleDeleteRow(id: number) {
    if (!table || !canEdit || !isEditing) return
    pushSnapshot()
    await customTableApi.deleteRow(taskId, id)
    setTable({ ...table, rows: table.rows.filter((r) => r.id !== id) })
  }

  async function handleSetCell(rowIdArg: number, columnId: number, value: string) {
    if (!table || !canEdit || !isEditing) return
    pushSnapshot()
    await customTableApi.setCell(taskId, rowIdArg, columnId, value || null)
    setTable({
      ...table,
      rows: table.rows.map((r) =>
        r.id === rowIdArg
          ? {
              ...r,
              cells: {
                ...r.cells,
                [columnId]: {
                  value: value || null,
                  color: r.cells[columnId]?.color ?? null,
                  tags: r.cells[columnId]?.tags ?? [],
                },
              },
            }
          : r,
      ),
    })
  }

  async function handleSetCellColor(rowIdArg: number, columnId: number, color: string | null) {
    if (!table || !canEdit || !isEditing) return
    pushSnapshot()
    await customTableApi.setCellColor(taskId, rowIdArg, columnId, color)
    setTable({
      ...table,
      rows: table.rows.map((r) =>
        r.id === rowIdArg
          ? {
              ...r,
              cells: {
                ...r.cells,
                [columnId]: { value: r.cells[columnId]?.value ?? null, color, tags: r.cells[columnId]?.tags ?? [] },
              },
            }
          : r,
      ),
    })
    setCellColorPicker(null)
  }

  function updateCellState(rowIdArg: number, columnId: number, cell: Cell) {
    setTable((prev) =>
      prev
        ? { ...prev, rows: prev.rows.map((r) => (r.id === rowIdArg ? { ...r, cells: { ...r.cells, [columnId]: cell } } : r)) }
        : prev,
    )
  }

  async function handleAddCellTag(rowIdArg: number, columnId: number, name: string) {
    if (!canEdit || !isEditing) return
    const { data } = await customTableApi.addCellTag(taskId, rowIdArg, columnId, name)
    updateCellState(rowIdArg, columnId, data)
    // The picker's suggestion list is a local snapshot, so a freshly-created tag needs a
    // refetch to show up as a suggestion elsewhere in the table.
    tagsApi.getAllTags().then((res) => setAllTags(res.data))
  }

  async function handleRemoveCellTag(rowIdArg: number, columnId: number, tagId: number) {
    if (!canEdit || !isEditing) return
    const { data } = await customTableApi.removeCellTag(taskId, rowIdArg, columnId, tagId)
    updateCellState(rowIdArg, columnId, data)
  }

  async function handleColumnDrop(targetColumnId: number) {
    const draggedId = draggedColumnId.current
    draggedColumnId.current = null
    if (!table || !canEdit || !isEditing || draggedId === null || draggedId === targetColumnId) return

    pushSnapshot()
    const columns = [...table.columns]
    const fromIndex = columns.findIndex((c) => c.id === draggedId)
    const toIndex = columns.findIndex((c) => c.id === targetColumnId)
    const [moved] = columns.splice(fromIndex, 1)
    columns.splice(toIndex, 0, moved)

    setTable({ ...table, columns })
    await customTableApi.reorderColumns(taskId, columns.map((c) => c.id))
  }

  async function handleRowDrop(targetRowId: number) {
    const draggedId = draggedRowId.current
    draggedRowId.current = null
    if (!table || !canEdit || !isEditing || draggedId === null || draggedId === targetRowId) return

    pushSnapshot()
    const rows = [...table.rows]
    const fromIndex = rows.findIndex((r) => r.id === draggedId)
    const toIndex = rows.findIndex((r) => r.id === targetRowId)
    const [moved] = rows.splice(fromIndex, 1)
    rows.splice(toIndex, 0, moved)

    setTable({ ...table, rows })
    await customTableApi.reorderRows(taskId, rows.map((r) => r.id))
  }

  function handleCopyColumn(column: Column) {
    if (!table) return
    setClipboard({ type: 'column', values: table.rows.map((r) => r.cells[column.id] ?? EMPTY_CELL) })
  }

  async function handlePasteColumn(column: Column) {
    if (!table || !canEdit || !isEditing || !clipboard || clipboard.type !== 'column') return
    pushSnapshot()
    await Promise.all(
      table.rows.flatMap((row, i) => {
        const cell = clipboard.values[i] ?? EMPTY_CELL
        return [
          customTableApi.setCell(taskId, row.id, column.id, cell.value),
          customTableApi.setCellColor(taskId, row.id, column.id, cell.color),
        ]
      }),
    )
    setTable({
      ...table,
      // Tags aren't part of the copy/paste payload sent to the backend, so the pasted-in
      // cell keeps whatever tags it already had rather than borrowing the source cell's.
      rows: table.rows.map((row, i) => ({
        ...row,
        cells: {
          ...row.cells,
          [column.id]: { ...(clipboard.values[i] ?? EMPTY_CELL), tags: row.cells[column.id]?.tags ?? [] },
        },
      })),
    })
  }

  function handleCopyRow(row: Row) {
    if (!table) return
    setClipboard({ type: 'row', values: table.columns.map((c) => row.cells[c.id] ?? EMPTY_CELL) })
  }

  async function handlePasteRow(row: Row) {
    if (!table || !canEdit || !isEditing || !clipboard || clipboard.type !== 'row') return
    pushSnapshot()
    await Promise.all(
      table.columns.flatMap((c, i) => {
        const cell = clipboard.values[i] ?? EMPTY_CELL
        return [
          customTableApi.setCell(taskId, row.id, c.id, cell.value),
          customTableApi.setCellColor(taskId, row.id, c.id, cell.color),
        ]
      }),
    )
    setTable({
      ...table,
      rows: table.rows.map((r) =>
        r.id === row.id
          ? {
              ...r,
              cells: Object.fromEntries(
                table.columns.map((c, i) => [
                  c.id,
                  { ...(clipboard.values[i] ?? EMPTY_CELL), tags: r.cells[c.id]?.tags ?? [] },
                ]),
              ),
            }
          : r,
      ),
    })
  }

  async function handleSetColumnColor(columnId: number, color: string | null) {
    if (!table || !canEdit || !isEditing) return
    pushSnapshot()
    await customTableApi.setColumnColor(taskId, columnId, color)
    setTable({
      ...table,
      columns: table.columns.map((c) => (c.id === columnId ? { ...c, color } : c)),
    })
  }

  async function handleSetRowColor(id: number, color: string | null) {
    if (!table || !canEdit || !isEditing) return
    pushSnapshot()
    await customTableApi.setRowColor(taskId, id, color)
    setTable({
      ...table,
      rows: table.rows.map((r) => (r.id === id ? { ...r, color } : r)),
    })
  }

  if (loading || !table) {
    return <p className="text-sm text-gray-500 dark:text-gray-400">{t('customTable.loading')}</p>
  }

  const hasColumns = table.columns.length > 0
  const canInteract = canEdit && isEditing
  const defaultTableLabel = isSubTable ? t('customTable.subTable') : t('customTable.customTableName')

  return (
    <div
      className={`space-y-3 rounded-xl border border-gray-200 bg-white p-6 shadow-sm dark:border-gray-800 dark:bg-gray-900 ${
        hasColumns || isSubTable ? 'w-full' : 'mx-auto max-w-2xl'
      }`}
    >
      {confirmDeleteTable && (
        <ConfirmDialog
          title={t('customTable.deleteTableTitle')}
          message={t('customTable.deleteTableMessage')}
          confirmLabel={t('common.delete')}
          onCancel={() => setConfirmDeleteTable(false)}
          onConfirm={() => {
            setConfirmDeleteTable(false)
            handleDeleteTable()
          }}
        />
      )}
      {confirmDeleteSubTable && (
        <ConfirmDialog
          title={t('customTable.deleteSubTableTitle')}
          message={t('customTable.deleteSubTableMessage')}
          confirmLabel={t('common.delete')}
          onCancel={() => setConfirmDeleteSubTable(false)}
          onConfirm={() => {
            setConfirmDeleteSubTable(false)
            handleDeleteSubTable()
          }}
        />
      )}
      {pendingImportFile && (
        <ConfirmDialog
          title={t('customTable.importTitle')}
          message={t('customTable.importMessage', { fileName: pendingImportFile.name })}
          confirmLabel={importing ? t('customTable.importing') : t('customTable.import')}
          onCancel={() => setPendingImportFile(null)}
          onConfirm={handleImportExcel}
        />
      )}
      <div className="flex items-center justify-between gap-3">
        {isEditing ? (
          <input
            key={table.name ?? ''}
            defaultValue={table.name ?? ''}
            placeholder={defaultTableLabel}
            onBlur={(e) => {
              const value = e.target.value.trim()
              if (value !== (table.name ?? '')) {
                handleRenameTable(value || null)
              }
            }}
            className="min-w-0 flex-1 rounded border border-gray-300 px-2 py-1 text-sm font-semibold text-gray-900 focus:border-gray-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
          />
        ) : (
          <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">{table.name || defaultTableLabel}</h2>
        )}
        <div className="flex shrink-0 items-center gap-3">
          {isSubTable && canInteract && (
            <button
              type="button"
              onClick={() => setConfirmDeleteSubTable(true)}
              className="text-xs text-red-600 hover:underline dark:text-red-400"
            >
              {t('customTable.deleteSubTable')}
            </button>
          )}
          {!isSubTable && canInteract && (
            <>
              <input
                ref={importFileInputRef}
                type="file"
                accept={IMPORT_ACCEPT}
                className="hidden"
                onChange={(e) => {
                  const file = e.target.files?.[0] ?? null
                  setImportError(null)
                  setPendingImportFile(file)
                  e.target.value = ''
                }}
              />
              <button
                type="button"
                onClick={() => importFileInputRef.current?.click()}
                className="rounded-md border border-gray-300 px-2.5 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
              >
                {t('customTable.import')}
              </button>
            </>
          )}
          {!isSubTable && canInteract && hasColumns && (
            <button
              type="button"
              onClick={handleExportExcel}
              className="rounded-md border border-gray-300 px-2.5 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
            >
              {t('customTable.export')}
            </button>
          )}
          {!isSubTable && canInteract && hasColumns && (
            <button
              type="button"
              onClick={() => setConfirmDeleteTable(true)}
              className="text-xs text-red-600 hover:underline dark:text-red-400"
            >
              {t('customTable.deleteTable')}
            </button>
          )}
          {!isSubTable && canEdit && (
            <button
              type="button"
              onClick={() => setLocalIsEditing((prev) => !prev)}
              className="rounded-md border border-gray-300 px-2.5 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
            >
              {isEditing ? t('common.close') : t('common.edit')}
            </button>
          )}
        </div>
      </div>
      {importError && (
        <p role="alert" className="text-xs text-red-600 dark:text-red-400">
          {importError}
        </p>
      )}

      {!hasColumns ? (
        <p className="text-sm text-gray-500 dark:text-gray-400">{t('customTable.emptyColumns')}</p>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full min-w-[500px] border-collapse text-sm">
            <thead>
              <tr>
                <th className="w-6 border border-gray-200 bg-gray-50 p-1 dark:border-gray-800 dark:bg-gray-800"></th>
                {table.columns.map((column) => (
                  <th
                    key={column.id}
                    className="w-40 min-w-[10rem] border border-gray-200 bg-gray-50 p-1 dark:border-gray-800 dark:bg-gray-800"
                    style={paletteSwatch(column.color, isDark)}
                    onDragOver={(e) => canInteract && e.preventDefault()}
                    onDrop={() => handleColumnDrop(column.id)}
                  >
                    <div className="flex items-center gap-1">
                      {canInteract && (
                        <span
                          draggable
                          onDragStart={() => {
                            draggedColumnId.current = column.id
                          }}
                          className="shrink-0 cursor-move select-none text-gray-400 dark:text-gray-600"
                          title={t('customTable.dragToReorder')}
                        >
                          ⠿
                        </span>
                      )}
                      <input
                        key={column.name}
                        defaultValue={column.name}
                        placeholder={t('customTable.columnNamePlaceholder')}
                        readOnly={!canInteract || !canRenameColumns}
                        title={!canRenameColumns ? t('customTable.renameColumnDenied') : undefined}
                        onBlur={(e) => {
                          if (!canInteract || !canRenameColumns) return
                          const value = e.target.value.trim()
                          if (value && value !== column.name) {
                            handleRenameColumn(column.id, value)
                          } else {
                            e.target.value = column.name
                          }
                        }}
                        className="w-full min-w-0 rounded border border-transparent bg-transparent px-1 py-1 text-xs font-medium hover:border-gray-300 focus:border-gray-500 focus:outline-none read-only:hover:border-transparent dark:text-gray-100 dark:hover:border-gray-600"
                      />
                      {canInteract && (
                        <RowColumnMenu
                          currentColor={column.color}
                          canPaste={clipboard?.type === 'column'}
                          onCopy={() => handleCopyColumn(column)}
                          onPaste={() => handlePasteColumn(column)}
                          onColorSelect={(color) => handleSetColumnColor(column.id, color)}
                          onDelete={() => handleDeleteColumn(column.id)}
                        />
                      )}
                    </div>
                  </th>
                ))}
                <th className="border border-gray-200 bg-gray-50 p-1 dark:border-gray-800 dark:bg-gray-800"></th>
              </tr>
            </thead>
            <tbody>
              {table.rows.map((row) => (
                <Fragment key={row.id}>
                  <tr
                    style={paletteSwatch(row.color, isDark)}
                    onDragOver={(e) => canInteract && e.preventDefault()}
                    onDrop={() => handleRowDrop(row.id)}
                  >
                    <td className="border border-gray-200 p-1 text-center dark:border-gray-800">
                      {canInteract && (
                        <span
                          draggable
                          onDragStart={() => {
                            draggedRowId.current = row.id
                          }}
                          className="cursor-move select-none text-gray-400"
                          title={t('customTable.dragToReorder')}
                        >
                          ⠿
                        </span>
                      )}
                    </td>
                    {table.columns.map((column) => {
                      const cell = row.cells[column.id] ?? EMPTY_CELL
                      const isPickerOpen =
                        cellColorPicker?.rowId === row.id && cellColorPicker?.columnId === column.id
                      return (
                        <td
                          key={column.id}
                          className="relative w-40 min-w-[10rem] border border-gray-200 p-1 dark:border-gray-800"
                          style={paletteSwatch(cell.color ?? column.color, isDark)}
                          onContextMenu={(e) => {
                            e.preventDefault()
                            if (!canInteract) return
                            setCellColorPicker(isPickerOpen ? null : { rowId: row.id, columnId: column.id })
                          }}
                        >
                          <CellEditor
                            key={cell.value ?? ''}
                            value={cell.value}
                            tags={cell.tags}
                            allTags={allTags}
                            canEdit={canInteract}
                            onCommitValue={(value) => handleSetCell(row.id, column.id, value)}
                            onAddTag={(name) => handleAddCellTag(row.id, column.id, name)}
                            onRemoveTag={(tagId) => handleRemoveCellTag(row.id, column.id, tagId)}
                          />
                          {isPickerOpen && (
                            <div className="cell-color-popover absolute left-0 top-full z-30 mt-1 rounded-md border border-gray-200 bg-white shadow-lg dark:border-gray-700 dark:bg-gray-800">
                              <ColorPicker
                                currentColor={cell.color}
                                onSelect={(color) => handleSetCellColor(row.id, column.id, color)}
                              />
                            </div>
                          )}
                        </td>
                      )
                    })}
                    <td className="border border-gray-200 p-1 text-center dark:border-gray-800">
                      {canInteract && (
                        <RowColumnMenu
                          currentColor={row.color}
                          canPaste={clipboard?.type === 'row'}
                          onCopy={() => handleCopyRow(row)}
                          onPaste={() => handlePasteRow(row)}
                          onColorSelect={(color) => handleSetRowColor(row.id, color)}
                          onDelete={() => handleDeleteRow(row.id)}
                          onCreateSubTable={row.hasSubTable ? undefined : () => handleCreateSubTable(row)}
                        />
                      )}
                    </td>
                  </tr>
                  {row.hasSubTable && (
                    <tr>
                      <td
                        colSpan={table.columns.length + 2}
                        className="border border-gray-200 bg-gray-50/60 p-2 dark:border-gray-800 dark:bg-gray-800/40"
                      >
                        <button
                          type="button"
                          onClick={() => toggleSubTable(row.id)}
                          className="flex items-center gap-1 text-xs text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
                        >
                          <span>{expandedSubTables.has(row.id) ? '▾' : '▸'}</span>
                          <span>↳ {t('customTable.subTable')}</span>
                        </button>
                        {expandedSubTables.has(row.id) && (
                          <div className="mt-2 pl-6">
                            <CustomTableEditor
                              taskId={taskId}
                              canEdit={canEdit}
                              canRenameColumns={canRenameColumns}
                              rowId={row.id}
                              parentKey={undoKey}
                              onDeleted={() => handleRowSubTableFlag(row.id, false)}
                              parentIsEditing={isEditing}
                            />
                          </div>
                        )}
                      </td>
                    </tr>
                  )}
                </Fragment>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {canInteract && (
        <div className="flex flex-wrap items-center gap-3 pt-1">
          <button
            type="button"
            onClick={handleAddRow}
            disabled={table.columns.length === 0}
            className="rounded-md border border-gray-300 px-3 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-50 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
          >
            {t('customTable.addRow')}
          </button>

          <form onSubmit={handleAddColumn} className="flex items-center gap-2">
            <input
              value={newColumnName}
              onChange={(e) => setNewColumnName(e.target.value)}
              placeholder={t('customTable.newColumnNamePlaceholder')}
              className="rounded-md border border-gray-300 px-2 py-1 text-xs dark:border-gray-700 dark:bg-gray-800 dark:text-gray-100"
            />
            <button
              type="submit"
              className="rounded-md bg-[var(--accent-600)] px-3 py-1 text-xs font-medium text-white hover:bg-[var(--accent-700)]"
            >
              {t('customTable.addColumn')}
            </button>
          </form>
        </div>
      )}
    </div>
  )
}
