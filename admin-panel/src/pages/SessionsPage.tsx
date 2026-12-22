import { useCallback, useEffect, useState } from 'react'
import { admin } from '../lib/api'
import type { AdminMessage, AdminSession } from '../lib/types'
import { formatDate } from '../lib/format'

const PAGE_SIZE = 15

export function SessionsPage() {
  const [items, setItems] = useState<AdminSession[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [selected, setSelected] = useState<AdminSession | null>(null)
  const [messages, setMessages] = useState<AdminMessage[]>([])

  const load = useCallback(async () => {
    setError(null)
    try {
      const result = await admin.listSessions(page, PAGE_SIZE, search || undefined)
      setItems(result.items)
      setTotal(result.totalCount)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load conversations')
    }
  }, [page, search])

  useEffect(() => {
    void load()
  }, [load])

  async function open(session: AdminSession) {
    setSelected(session)
    setMessages([])
    try {
      setMessages(await admin.sessionMessages(session.id))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load messages')
    }
  }

  const pageCount = Math.max(1, Math.ceil(total / PAGE_SIZE))

  return (
    <div className="page">
      <header className="page-head">
        <h1>Conversations</h1>
        <p className="muted">Every session opened through the widget or the API.</p>
      </header>

      <div className="toolbar">
        <input
          placeholder="Search by title or client id"
          value={search}
          onChange={(e) => {
            setPage(1)
            setSearch(e.target.value)
          }}
        />
        <button className="btn ghost" onClick={() => void load()}>
          Refresh
        </button>
      </div>

      {error && <div className="alert error">{error}</div>}

      <div className="split">
        <div className="card">
          <table className="table">
            <thead>
              <tr>
                <th>Title</th>
                <th>Owner</th>
                <th>Msgs</th>
                <th>Updated</th>
              </tr>
            </thead>
            <tbody>
              {items.map((session) => (
                <tr
                  key={session.id}
                  className={selected?.id === session.id ? 'clickable selected' : 'clickable'}
                  onClick={() => void open(session)}
                >
                  <td>{session.title ?? <span className="muted">Untitled</span>}</td>
                  <td className="small">
                    {session.userId ? `user ${session.userId.slice(0, 8)}` : `guest ${session.clientId?.slice(0, 8) ?? '—'}`}
                  </td>
                  <td>{session.messageCount}</td>
                  <td>{formatDate(session.lastUpdatedAt)}</td>
                </tr>
              ))}
              {items.length === 0 && (
                <tr>
                  <td colSpan={4} className="muted">No conversations yet.</td>
                </tr>
              )}
            </tbody>
          </table>

          <div className="pager">
            <button className="btn ghost" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>
              Previous
            </button>
            <span className="muted">Page {page} of {pageCount}</span>
            <button className="btn ghost" disabled={page >= pageCount} onClick={() => setPage((p) => p + 1)}>
              Next
            </button>
          </div>
        </div>

        <div className="card transcript">
          {selected ? (
            <>
              <h2>{selected.title ?? 'Untitled session'}</h2>
              <p className="muted small">Session {selected.id}</p>
              <div className="messages">
                {messages.map((message) => (
                  <div key={message.id} className={`bubble ${message.role === 'user' ? 'user' : 'assistant'}`}>
                    <div className="bubble-head">
                      <span>{message.role}</span>
                      <small>{formatDate(message.createdAt)}</small>
                    </div>
                    <p>{message.content}</p>
                  </div>
                ))}
                {messages.length === 0 && <p className="muted">No messages in this session.</p>}
              </div>
            </>
          ) : (
            <p className="muted">Select a conversation to read its transcript.</p>
          )}
        </div>
      </div>
    </div>
  )
}
