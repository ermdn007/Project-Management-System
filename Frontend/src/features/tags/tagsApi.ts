import { api } from '../../lib/api'
import type { Tag, TagReportItem } from './types'

export function getAllTags() {
  return api.get<Tag[]>('/api/tags')
}

export function getTagReport() {
  return api.get<TagReportItem[]>('/api/tags/report')
}
