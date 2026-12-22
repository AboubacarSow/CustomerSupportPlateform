import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { admin } from '../lib/api'
import type { Dashboard } from '../lib/types'
import { formatDate, statusClass } from '../lib/format'

export function DashboardPage() {
  const [data, setData] = useState<Dashboard | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    admin
      .dashboard()
      .then((result) => !cancelled && setData(result))
      .catch((err: unknown) => !cancelled && setError(err instanceof Error ? err.message : 'Failed to load'))
    return () => {
      cancelled = true
    }
  }, [])

  if (error) return <div className="alert error">{error}</div>
  if (!data) return <div className="muted">Loading…</div>

  const maxActivity = Math.max(1, ...data.activity.map((d) => Math.max(d.sessions, d.messages)))

  return (
    <div className="page">
      <header className="page-head">
        <h1>Overview</h1>
        <p className="muted">Knowledge base, conversations and accounts at a glance.</p>
      </header>

      <section className="stat-grid">
        <Stat label="Documents" value={data.totalDocuments} hint={`${data.indexedDocuments} indexed`} />
        <Stat label="Indexing failures" value={data.failedDocuments} hint={`${data.pendingDocuments} pending`} tone={data.failedDocuments > 0 ? 'warn' : undefined} />
        <Stat label="Conversations" value={data.totalSessions} hint={`${data.totalMessages} messages`} />
        <Stat label="Accounts" value={data.totalUsers} hint={`${data.adminUsers} admin`} />
        <Stat label="Outbox backlog" value={data.pendingOutboxMessages} hint={`${data.deadLetteredMessages} dead-lettered`} tone={data.deadLetteredMessages > 0 ? 'warn' : undefined} />
      </section>

      <section className="card">
        <h2>Last 7 days</h2>
        <div className="bars">
          {data.activity.map((day) => (
            <div className="bar-col" key={day.date}>
              <div className="bar-pair">
                <div
                  className="bar sessions"
                  style={{ height: `${(day.sessions / maxActivity) * 100}%` }}
                  title={`${day.sessions} sessions`}
                />
                <div
                  className="bar messages"
                  style={{ height: `${(day.messages / maxActivity) * 100}%` }}
                  title={`${day.messages} messages`}
                />
              </div>
              <small>{day.date.slice(5)}</small>
            </div>
          ))}
        </div>
        <div className="legend">
          <span><i className="dot sessions" /> Sessions</span>
          <span><i className="dot messages" /> Messages</span>
        </div>
      </section>

      <div className="two-col">
        <section className="card">
          <div className="card-head">
            <h2>Recent documents</h2>
            <Link to="/documents" className="link">View all</Link>
          </div>
          <table className="table">
            <thead>
              <tr>
                <th>Title</th>
                <th>Language</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {data.recentDocuments.map((doc) => (
                <tr key={doc.id}>
                  <td>{doc.title}</td>
                  <td>{doc.language}</td>
                  <td>
                    <span className={`badge ${statusClass(doc.status)}`}>{doc.status}</span>
                  </td>
                </tr>
              ))}
              {data.recentDocuments.length === 0 && (
                <tr>
                  <td colSpan={3} className="muted">No documents yet.</td>
                </tr>
              )}
            </tbody>
          </table>
        </section>

        <section className="card">
          <div className="card-head">
            <h2>Recent conversations</h2>
            <Link to="/sessions" className="link">View all</Link>
          </div>
          <table className="table">
            <thead>
              <tr>
                <th>Session</th>
                <th>Messages</th>
                <th>Updated</th>
              </tr>
            </thead>
            <tbody>
              {data.recentSessions.map((session) => (
                <tr key={session.id}>
                  <td>{session.title ?? <span className="muted">Untitled</span>}</td>
                  <td>{session.messageCount}</td>
                  <td>{formatDate(session.lastUpdatedAt)}</td>
                </tr>
              ))}
              {data.recentSessions.length === 0 && (
                <tr>
                  <td colSpan={3} className="muted">No conversations yet.</td>
                </tr>
              )}
            </tbody>
          </table>
        </section>
      </div>
    </div>
  )
}

function Stat({ label, value, hint, tone }: { label: string; value: number; hint?: string; tone?: 'warn' }) {
  return (
    <div className={`card stat ${tone ?? ''}`}>
      <small>{label}</small>
      <strong>{value}</strong>
      {hint && <span className="muted">{hint}</span>}
    </div>
  )
}
