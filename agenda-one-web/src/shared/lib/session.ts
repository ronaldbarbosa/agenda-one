import type { AccessSession } from '../types/session'

const sessionKey = 'agenda-one.session'

export function hasValidRefreshToken(session: AccessSession | null): boolean {
  if (!session?.tokenRenovacao || !session.renovacaoExpiraEm) return false
  const refreshExpiration = new Date(session.renovacaoExpiraEm).getTime()
  return Number.isFinite(refreshExpiration) && refreshExpiration > Date.now()
}

export function isAccessTokenExpiringSoon(
  session: AccessSession | null,
  leewayMs = 60_000,
): boolean {
  if (!session?.token) return true
  const expiration = new Date(session.expiraEm).getTime()
  return !Number.isFinite(expiration) || expiration - Date.now() <= leewayMs
}

export function getSession<TUser = unknown>(): AccessSession<TUser> | null {
  try {
    const savedSession = sessionStorage.getItem(sessionKey)
    if (!savedSession) return null

    const session = JSON.parse(savedSession) as AccessSession<TUser>
    const expiration = new Date(session.expiraEm).getTime()
    const accessValid = Number.isFinite(expiration) && expiration > Date.now()
    if (!session.token || (!accessValid && !hasValidRefreshToken(session))) {
      clearSession()
      return null
    }
    return session
  } catch {
    clearSession()
    return null
  }
}

export function saveSession<TUser>(session: AccessSession<TUser>) {
  sessionStorage.setItem(sessionKey, JSON.stringify(session))
}

export function clearSession() {
  try {
    sessionStorage.removeItem(sessionKey)
  } catch {
    // Storage may be disabled by the browser; the in-memory session still ends.
  }
}
