import { createContext, useCallback, useContext, useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import * as customTableApi from './customTableApi'
import type { CustomTable } from './types'

interface TableController {
  refresh: (data: CustomTable) => void
  setRowSubTableFlag: (rowId: number, hasSubTable: boolean) => void
}

type UndoEntry =
  | { kind: 'snapshot'; key: string; taskId: number; rowId?: number; snapshot: CustomTable }
  | { kind: 'subtableCreated'; taskId: number; rowId: number; parentKey: string }
  | { kind: 'subtableDeleted'; taskId: number; rowId: number; parentKey: string; snapshot: CustomTable }

interface TableUndoContextValue {
  historyLength: number
  pushSnapshot: (key: string, taskId: number, rowId: number | undefined, snapshot: CustomTable) => void
  pushSubTableCreated: (taskId: number, rowId: number, parentKey: string) => void
  pushSubTableDeleted: (taskId: number, rowId: number, parentKey: string, snapshot: CustomTable) => void
  registerTable: (key: string, controller: TableController) => () => void
  undo: () => Promise<void>
}

const TableUndoContext = createContext<TableUndoContextValue | null>(null)

const MAX_HISTORY = 10

export function TableUndoProvider({ children }: { children: ReactNode }) {
  const historyRef = useRef<UndoEntry[]>([])
  const [historyLength, setHistoryLength] = useState(0)
  const registryRef = useRef<Map<string, TableController>>(new Map())

  const pushEntry = useCallback((entry: UndoEntry) => {
    historyRef.current = [...historyRef.current, entry].slice(-MAX_HISTORY)
    setHistoryLength(historyRef.current.length)
  }, [])

  const pushSnapshot = useCallback(
    (key: string, taskId: number, rowId: number | undefined, snapshot: CustomTable) => {
      pushEntry({ kind: 'snapshot', key, taskId, rowId, snapshot })
    },
    [pushEntry],
  )

  const pushSubTableCreated = useCallback(
    (taskId: number, rowId: number, parentKey: string) => {
      pushEntry({ kind: 'subtableCreated', taskId, rowId, parentKey })
    },
    [pushEntry],
  )

  const pushSubTableDeleted = useCallback(
    (taskId: number, rowId: number, parentKey: string, snapshot: CustomTable) => {
      pushEntry({ kind: 'subtableDeleted', taskId, rowId, parentKey, snapshot })
    },
    [pushEntry],
  )

  const registerTable = useCallback((key: string, controller: TableController) => {
    registryRef.current.set(key, controller)
    return () => {
      registryRef.current.delete(key)
    }
  }, [])

  const undo = useCallback(async () => {
    const entry = historyRef.current[historyRef.current.length - 1]
    if (!entry) return

    historyRef.current = historyRef.current.slice(0, -1)
    setHistoryLength(historyRef.current.length)

    if (entry.kind === 'snapshot') {
      const { data } =
        entry.rowId !== undefined
          ? await customTableApi.restoreSubTable(entry.taskId, entry.rowId, entry.snapshot)
          : await customTableApi.restoreTable(entry.taskId, entry.snapshot)
      registryRef.current.get(entry.key)?.refresh(data)
    } else if (entry.kind === 'subtableCreated') {
      await customTableApi.deleteSubTable(entry.taskId, entry.rowId)
      registryRef.current.get(entry.parentKey)?.setRowSubTableFlag(entry.rowId, false)
    } else {
      await customTableApi.restoreSubTable(entry.taskId, entry.rowId, entry.snapshot)
      registryRef.current.get(entry.parentKey)?.setRowSubTableFlag(entry.rowId, true)
    }
  }, [])

  return (
    <TableUndoContext.Provider
      value={{ historyLength, pushSnapshot, pushSubTableCreated, pushSubTableDeleted, registerTable, undo }}
    >
      {children}
    </TableUndoContext.Provider>
  )
}

export function useTableUndo() {
  const ctx = useContext(TableUndoContext)
  if (!ctx) {
    throw new Error('useTableUndo must be used within a TableUndoProvider')
  }
  return ctx
}

export function UndoButton() {
  const { t } = useTranslation()
  const { historyLength, undo } = useTableUndo()
  return (
    <button
      type="button"
      onClick={undo}
      disabled={historyLength === 0}
      className="rounded-md border border-gray-300 px-3 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-50 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
    >
      ↺ {t('customTable.undo')}
    </button>
  )
}
