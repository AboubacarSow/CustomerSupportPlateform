import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { admin } from '../lib/api'
import type { DocumentDto } from '../lib/types'
import { formatBytes, formatDate, statusClass } from '../lib/format'

const PAGE_SIZE = 10

export function DocumentsPage() {
  const [items, setItems] = useState<DocumentDto[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [status, setStatus] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [showUpload, setShowUpload] = useState(false)

  const load = useCallback(async () => {
    setLoading(true)
    setError(null)
    try {
      const result = await admin.listDocuments(page, PAGE_SIZE, status || undefined)
      setItems(result.items)
      setTotal(result.totalCount)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load documents')
    } finally {
      setLoading(false)
    }
  }, [page, status])

  useEffect(() => {
    void load()
  }, [load])

  const pageCount = Math.max(1, Math.ceil(total / PAGE_SIZE))

  async function remove(doc: DocumentDto) {
    if (!window.confirm(`Delete "${doc.title}" and all its indexed chunks?`)) return
    try {
      await admin.deleteDocument(doc.id)
      await load()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed')
    }
  }

  return (
    <div className="page">
      <header className="page-head row">
        <div>
          <h1>Documents</h1>
          <p className="muted">Everything the assistant is allowed to answer from.</p>
        </div>
        <button className="btn primary" onClick={() => setShowUpload((v) => !v)}>
          {showUpload ? 'Close' : 'Upload document'}
        </button>
      </header>

      {showUpload && (
        <UploadForm
          onUploaded={async () => {
            setShowUpload(false)
            setPage(1)
            await load()
          }}
        />
      )}

      <div className="toolbar">
        <label className="inline">
          Status
          <select
            value={status}
            onChange={(e) => {
              setPage(1)
              setStatus(e.target.value)
            }}
          >
            <option value="">All</option>
            <option value="Pending">Pending</option>
            <option value="Indexing">Indexing</option>
            <option value="Indexed">Indexed</option>
            <option value="Failed">Failed</option>
          </select>
        </label>
        <button className="btn ghost" onClick={() => void load()}>
          Refresh
        </button>
      </div>

      {error && <div className="alert error">{error}</div>}

      <div className="card">
        <table className="table">
          <thead>
            <tr>
              <th>Title</th>
              <th>File</th>
              <th>Language</th>
              <th>Size</th>
              <th>Status</th>
              <th>Indexed at</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {items.map((doc) => (
              <tr key={doc.id}>
                <td>
                  <strong>{doc.title}</strong>
                  {doc.description && <div className="muted small">{doc.description}</div>}
                </td>
                <td>{doc.originalFileName}</td>
                <td>{doc.contentType}</td>
                <td>{formatBytes(doc.fileSize)}</td>
                <td>
                  <span className={`badge ${statusClass(doc.status)}`}>{doc.status}</span>
                </td>
                <td>{formatDate(doc.indexedAt)}</td>
                <td className="right">
                  <button className="btn ghost danger" onClick={() => void remove(doc)}>
                    Delete
                  </button>
                </td>
              </tr>
            ))}
            {!loading && items.length === 0 && (
              <tr>
                <td colSpan={7} className="muted">No documents found.</td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      <div className="pager">
        <button className="btn ghost" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>
          Previous
        </button>
        <span className="muted">
          Page {page} of {pageCount} · {total} documents
        </span>
        <button className="btn ghost" disabled={page >= pageCount} onClick={() => setPage((p) => p + 1)}>
          Next
        </button>
      </div>
    </div>
  )
}

function UploadForm({ onUploaded }: { onUploaded: () => Promise<void> | void }) {
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [language, setLanguage] = useState('1')
  const [file, setFile] = useState<File | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (!file) {
      setError('Choose a .md, .pdf or .docx file.')
      return
    }
    setBusy(true)
    setError(null)
    try {
      await admin.uploadDocument(title, description, Number(language), file)
      setTitle('')
      setDescription('')
      setFile(null)
      await onUploaded()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Upload failed')
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="card form" onSubmit={submit}>
      <h2>Upload a document</h2>
      <div className="form-grid">
        <label>
          Title
          <input value={title} required onChange={(e) => setTitle(e.target.value)} />
        </label>
        <label>
          Language
          <select value={language} onChange={(e) => setLanguage(e.target.value)}>
            <option value="1">English</option>
            <option value="2">Turkish</option>
          </select>
        </label>
        <label className="span-2">
          Description
          <input value={description} onChange={(e) => setDescription(e.target.value)} />
        </label>
        <label className="span-2">
          File (.md, .pdf, .docx — max 10 MB)
          <input
            type="file"
            accept=".md,.pdf,.docx"
            onChange={(e) => setFile(e.target.files?.[0] ?? null)}
          />
        </label>
      </div>
      {error && <div className="alert error">{error}</div>}
      <button className="btn primary" type="submit" disabled={busy}>
        {busy ? 'Uploading…' : 'Upload and index'}
      </button>
    </form>
  )
}
