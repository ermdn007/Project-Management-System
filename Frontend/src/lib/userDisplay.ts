interface NamedUser {
  email: string
  firstName: string | null
  lastName: string | null
}

export function displayName(user: NamedUser): string {
  const fullName = `${user.firstName ?? ''} ${user.lastName ?? ''}`.trim()
  return fullName || user.email
}

export function initials(user: NamedUser): string {
  const first = user.firstName?.trim()?.[0]
  const last = user.lastName?.trim()?.[0]
  const fromName = `${first ?? ''}${last ?? ''}`.toUpperCase()
  return fromName || user.email[0]?.toUpperCase() || '?'
}
