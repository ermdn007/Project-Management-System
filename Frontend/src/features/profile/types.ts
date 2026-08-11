export interface UserProfile {
  id: number
  email: string
  firstName: string | null
  lastName: string | null
  phoneNumbers: string[]
  contactEmails: string[]
}

export interface UpdateProfilePayload {
  firstName: string | null
  lastName: string | null
  phoneNumbers: string[]
  contactEmails: string[]
}
