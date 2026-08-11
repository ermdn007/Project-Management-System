import { api } from '../../lib/api'
import type { UpdateProfilePayload, UserProfile } from './types'

export function getMyProfile() {
  return api.get<UserProfile>('/api/users/me')
}

export function updateMyProfile(payload: UpdateProfilePayload) {
  return api.put<UserProfile>('/api/users/me', payload)
}
