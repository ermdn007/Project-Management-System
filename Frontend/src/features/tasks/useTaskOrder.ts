import { useState } from 'react'
import type { TaskItem } from './types'

function loadOrder(key: string): number[] {
  try {
    const stored = localStorage.getItem(key)
    return stored ? (JSON.parse(stored) as number[]) : []
  } catch {
    return []
  }
}

export function useTaskOrder(storageKey: string, userId: number | null, tasks: TaskItem[]) {
  const key = `${storageKey}:${userId ?? 'anon'}`
  const [order, setOrder] = useState<number[]>(() => loadOrder(key))

  const orderedTasks = [...tasks].sort((a, b) => {
    const ai = order.indexOf(a.id)
    const bi = order.indexOf(b.id)
    if (ai === -1 && bi === -1) return 0
    if (ai === -1) return 1
    if (bi === -1) return -1
    return ai - bi
  })

  function reorder(draggedId: number, targetId: number) {
    if (draggedId === targetId) return
    const ids = orderedTasks.map((t) => t.id)
    const fromIndex = ids.indexOf(draggedId)
    const toIndex = ids.indexOf(targetId)
    if (fromIndex === -1 || toIndex === -1) return

    const next = [...ids]
    const [moved] = next.splice(fromIndex, 1)
    next.splice(toIndex, 0, moved)

    setOrder(next)
    localStorage.setItem(key, JSON.stringify(next))
  }

  return { orderedTasks, reorder }
}
