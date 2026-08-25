import { api } from '../../lib/api'
import type { Cell, Column, CustomTable, Row } from './types'

export function getTable(taskId: number) {
  return api.get<CustomTable>(`/api/tasks/${taskId}/table`)
}

export function deleteTable(taskId: number) {
  return api.delete(`/api/tasks/${taskId}/table`)
}

export function setTableName(taskId: number, name: string | null) {
  return api.put(`/api/tasks/${taskId}/table/name`, { name })
}

export function setSubTableName(taskId: number, rowId: number, name: string | null) {
  return api.put(`/api/tasks/${taskId}/table/rows/${rowId}/subtable/name`, { name })
}

export function addColumn(taskId: number, name: string) {
  return api.post<Column>(`/api/tasks/${taskId}/table/columns`, { name })
}

export function renameColumn(taskId: number, columnId: number, name: string) {
  return api.put<Column>(`/api/tasks/${taskId}/table/columns/${columnId}`, { name })
}

export function deleteColumn(taskId: number, columnId: number) {
  return api.delete(`/api/tasks/${taskId}/table/columns/${columnId}`)
}

export function addRow(taskId: number) {
  return api.post<Row>(`/api/tasks/${taskId}/table/rows`)
}

export function deleteRow(taskId: number, rowId: number) {
  return api.delete(`/api/tasks/${taskId}/table/rows/${rowId}`)
}

export function setCell(taskId: number, rowId: number, columnId: number, value: string | null) {
  return api.put(`/api/tasks/${taskId}/table/cells/${rowId}/${columnId}`, { value })
}

export function addCellTag(taskId: number, rowId: number, columnId: number, name: string) {
  return api.post<Cell>(`/api/tasks/${taskId}/table/cells/${rowId}/${columnId}/tags`, { name })
}

export function removeCellTag(taskId: number, rowId: number, columnId: number, tagId: number) {
  return api.delete<Cell>(`/api/tasks/${taskId}/table/cells/${rowId}/${columnId}/tags/${tagId}`)
}

export function reorderColumns(taskId: number, ids: number[]) {
  return api.put(`/api/tasks/${taskId}/table/columns/reorder`, { ids })
}

export function reorderRows(taskId: number, ids: number[]) {
  return api.put(`/api/tasks/${taskId}/table/rows/reorder`, { ids })
}

function toRestorePayload(snapshot: CustomTable) {
  return {
    columns: snapshot.columns.map((c) => ({ name: c.name, color: c.color })),
    rows: snapshot.rows.map((r) => ({
      id: r.id,
      cells: snapshot.columns.map((c) => ({
        value: r.cells[c.id]?.value ?? null,
        color: r.cells[c.id]?.color ?? null,
        tagNames: (r.cells[c.id]?.tags ?? []).map((t) => t.name),
      })),
      color: r.color,
    })),
  }
}

export function restoreTable(taskId: number, snapshot: CustomTable) {
  return api.put<CustomTable>(`/api/tasks/${taskId}/table`, toRestorePayload(snapshot))
}

function toImportPayload(fileName: string, columnNames: string[], rows: (string | null)[][]) {
  return {
    fileName,
    columns: columnNames.map((name) => ({ name, color: null })),
    rows: rows.map((cells) => ({
      cells: cells.map((value) => ({ value, color: null, tagNames: [] })),
      color: null,
    })),
  }
}

/** Replaces the whole table with the contents of an imported Excel sheet (first row = column names). */
export function importTable(taskId: number, fileName: string, columnNames: string[], rows: (string | null)[][]) {
  return api.post<CustomTable>(`/api/tasks/${taskId}/table/import`, toImportPayload(fileName, columnNames, rows))
}

/** Records an activity-log entry for a client-side Excel export (the file itself never touches the backend). */
export function logExport(taskId: number, fileName: string) {
  return api.post(`/api/tasks/${taskId}/table/export-log`, { fileName })
}

export function setColumnColor(taskId: number, columnId: number, color: string | null) {
  return api.put<Column>(`/api/tasks/${taskId}/table/columns/${columnId}/color`, { color })
}

export function setRowColor(taskId: number, rowId: number, color: string | null) {
  return api.put<Row>(`/api/tasks/${taskId}/table/rows/${rowId}/color`, { color })
}

export function setCellColor(taskId: number, rowId: number, columnId: number, color: string | null) {
  return api.put(`/api/tasks/${taskId}/table/cells/${rowId}/${columnId}/color`, { color })
}

export function getSubTable(taskId: number, rowId: number) {
  return api.get<CustomTable>(`/api/tasks/${taskId}/table/rows/${rowId}/subtable`)
}

export function createSubTable(taskId: number, rowId: number) {
  return api.post<CustomTable>(`/api/tasks/${taskId}/table/rows/${rowId}/subtable`)
}

export function addSubTableColumn(taskId: number, rowId: number, name: string) {
  return api.post<Column>(`/api/tasks/${taskId}/table/rows/${rowId}/subtable/columns`, { name })
}

export function addSubTableRow(taskId: number, rowId: number) {
  return api.post<Row>(`/api/tasks/${taskId}/table/rows/${rowId}/subtable/rows`)
}

export function restoreSubTable(taskId: number, rowId: number, snapshot: CustomTable) {
  return api.put<CustomTable>(`/api/tasks/${taskId}/table/rows/${rowId}/subtable`, toRestorePayload(snapshot))
}

export function deleteSubTable(taskId: number, rowId: number) {
  return api.delete(`/api/tasks/${taskId}/table/rows/${rowId}/subtable`)
}
