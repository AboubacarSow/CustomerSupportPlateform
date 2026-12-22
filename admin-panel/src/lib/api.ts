import type {
  AdminMessage,
  AdminSession,
  AdminUser,
  AuthResponse,
  Dashboard,
  DocumentDto,
  Me,
  PagedResult,
} from './types'

const STORAGE_KEY = 'csp.admin.session'

export interface StoredSession {
  accessToken: string
  refreshToken: string
  accessTokenExpiresAt: string
  email: string
  firstName: string
  lastName: string
  roles: string[]
}

export function loadSession(): StoredSession | null {
  const raw = localStorage.getItem(STORAGE_KEY)
  if (!raw) return null
  try {
    return JSON.parse(raw) as StoredSession
  } catch {
    localStorage.removeItem(STORAGE_KEY)
    return null
  }
}

export function saveSession(session: StoredSession) {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(session))
}

export function clearSession() {
  localStorage.removeItem(STORAGE_KEY)
}

export class ApiError extends Error {
  status: number
  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

async function readError(response: Response): Promise<string> {
  const text = await response.text()
  if (!text) return response.statusText || `Request failed (${response.status})`
  try {
    const parsed = JSON.parse(text) as { detail?: string; title?: string; errors?: Record<string, string[]> }
    if (parsed.errors) return Object.values(parsed.errors).flat().join(' ')
    return parsed.detail ?? parsed.title ?? text
  } catch {
    return text
  }
}

async function refreshTokens(): Promise<StoredSession | null> {
  const current = loadSession()
  if (!current?.refreshToken) return null

  const response = await fetch('/api/auth/refresh', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ refreshToken: current.refreshToken }),
  })

  if (!response.ok) return null

  const data = (await response.json()) as AuthResponse
  const next: StoredSession = {
    accessToken: data.accessToken,
    refreshToken: data.refreshToken,
    accessTokenExpiresAt: data.accessTokenExpiresAt,
    email: data.email,
    firstName: data.firstName,
    lastName: data.lastName,
    roles: data.roles,
  }
  saveSession(next)
  return next
}

let refreshInFlight: Promise<StoredSession | null> | null = null

/** Fetches the API with the bearer token, refreshing it once on a 401. */
export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  let session = loadSession()

  const doFetch = (token: string | undefined) =>
    fetch(path, {
      ...init,
      headers: {
        ...(init.body instanceof FormData ? {} : { 'Content-Type': 'application/json' }),
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...(init.headers ?? {}),
      },
    })

  let response = await doFetch(session?.accessToken)

  if (response.status === 401) {
    refreshInFlight ??= refreshTokens().finally(() => {
      refreshInFlight = null
    })
    const refreshed = await refreshInFlight
    if (refreshed) {
      session = refreshed
      response = await doFetch(refreshed.accessToken)
    }
  }

  if (!response.ok) {
    throw new ApiError(response.status, await readError(response))
  }

  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

export const auth = {
  async login(email: string, password: string): Promise<StoredSession> {
    const response = await fetch('/api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password }),
    })
    if (!response.ok) throw new ApiError(response.status, await readError(response))
    const data = (await response.json()) as AuthResponse
    const session: StoredSession = {
      accessToken: data.accessToken,
      refreshToken: data.refreshToken,
      accessTokenExpiresAt: data.accessTokenExpiresAt,
      email: data.email,
      firstName: data.firstName,
      lastName: data.lastName,
      roles: data.roles,
    }
    saveSession(session)
    return session
  },

  async logout() {
    const session = loadSession()
    if (session?.refreshToken) {
      await fetch('/api/auth/logout', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${session.accessToken}` },
        body: JSON.stringify({ refreshToken: session.refreshToken }),
      }).catch(() => undefined)
    }
    clearSession()
  },

  me: () => api<Me>('/api/account/me'),
}

export const admin = {
  dashboard: () => api<Dashboard>('/api/admin/dashboard'),

  listDocuments: (page: number, pageSize: number, status?: string, language?: string) => {
    const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
    if (status) params.set('status', status)
    if (language) params.set('language', language)
    return api<PagedResult<DocumentDto>>(`/api/knowledges?${params.toString()}`)
  },

  getDocument: (id: string) => api<DocumentDto>(`/api/knowledges/${id}`),

  deleteDocument: (id: string) => api<void>(`/api/knowledges/${id}`, { method: 'DELETE' }),

  uploadDocument: (title: string, description: string, language: number, file: File) => {
    const form = new FormData()
    form.append('title', title)
    form.append('description', description)
    form.append('language', String(language))
    form.append('file', file)
    return api<{ id: string; title: string }>('/api/knowledges', { method: 'POST', body: form })
  },

  listUsers: (search?: string) => {
    const params = new URLSearchParams()
    if (search) params.set('search', search)
    const qs = params.toString()
    return api<AdminUser[]>(`/api/admin/users${qs ? `?${qs}` : ''}`)
  },

  setUserRoles: (id: string, roles: string[]) =>
    api<AdminUser>(`/api/admin/users/${id}/roles`, {
      method: 'PUT',
      body: JSON.stringify({ roles }),
    }),

  setUserLock: (id: string, lockedOut: boolean) =>
    api<AdminUser>(`/api/admin/users/${id}/lock`, {
      method: 'PUT',
      body: JSON.stringify({ lockedOut }),
    }),

  listSessions: (page: number, pageSize: number, search?: string) => {
    const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
    if (search) params.set('search', search)
    return api<PagedResult<AdminSession>>(`/api/admin/sessions?${params.toString()}`)
  },

  sessionMessages: (id: string) => api<AdminMessage[]>(`/api/admin/sessions/${id}/messages`),
}
