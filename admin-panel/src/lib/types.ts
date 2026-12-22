export type Role = 'Admin' | 'User' | 'System'

export interface AuthResponse {
  accessToken: string
  refreshToken: string
  accessTokenExpiresAt: string
  email: string
  firstName: string
  lastName: string
  roles: string[]
}

export interface Me {
  id: string
  email: string
  firstName: string
  lastName: string
  roles: string[]
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface DocumentDto {
  id: string
  title: string
  description: string | null
  contentType: string
  originalFileName: string
  fileSize: number
  status: 'Pending' | 'Indexing' | 'Indexed' | 'Failed'
  indexedAt: string | null
}

export interface DocumentSummary {
  id: string
  title: string
  language: string
  status: string
  indexedAt: string | null
  lastIndexError: string | null
  indexAttempts: number
}

export interface SessionSummary {
  id: string
  title: string | null
  userId: string | null
  clientId: string | null
  messageCount: number
  createdAt: string
  lastUpdatedAt: string
}

export interface DailyActivity {
  date: string
  sessions: number
  messages: number
}

export interface Dashboard {
  totalDocuments: number
  indexedDocuments: number
  pendingDocuments: number
  indexingDocuments: number
  failedDocuments: number
  totalSessions: number
  totalMessages: number
  totalUsers: number
  adminUsers: number
  deadLetteredMessages: number
  pendingOutboxMessages: number
  recentDocuments: DocumentSummary[]
  recentSessions: SessionSummary[]
  activity: DailyActivity[]
}

export interface AdminUser {
  id: string
  email: string
  firstName: string
  lastName: string
  roles: string[]
  lockedOut: boolean
  createdAt: string
}

export interface AdminSession {
  id: string
  title: string | null
  userId: string | null
  clientId: string | null
  messageCount: number
  createdAt: string
  lastUpdatedAt: string
}

export interface AdminMessage {
  id: string
  role: string
  content: string
  createdAt: string
}
