import { useCallback, useEffect, useState } from 'react'
import { admin } from '../lib/api'
import type { AdminUser } from '../lib/types'
import { formatDate } from '../lib/format'

export function UsersPage() {
  const [users, setUsers] = useState<AdminUser[]>([])
  const [search, setSearch] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busyId, setBusyId] = useState<string | null>(null)

  const load = useCallback(async () => {
    setError(null)
    try {
      setUsers(await admin.listUsers(search || undefined))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load accounts')
    }
  }, [search])

  useEffect(() => {
    void load()
  }, [load])

  async function toggleAdmin(user: AdminUser) {
    const isAdmin = user.roles.includes('Admin')
    const roles = isAdmin ? ['User'] : ['User', 'Admin']
    setBusyId(user.id)
    setError(null)
    try {
      const updated = await admin.setUserRoles(user.id, roles)
      setUsers((current) => current.map((u) => (u.id === updated.id ? updated : u)))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not update roles')
    } finally {
      setBusyId(null)
    }
  }

  async function toggleLock(user: AdminUser) {
    setBusyId(user.id)
    setError(null)
    try {
      const updated = await admin.setUserLock(user.id, !user.lockedOut)
      setUsers((current) => current.map((u) => (u.id === updated.id ? updated : u)))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not update the account')
    } finally {
      setBusyId(null)
    }
  }

  return (
    <div className="page">
      <header className="page-head">
        <h1>Users</h1>
        <p className="muted">Roles control access to the knowledge base; locked accounts cannot sign in.</p>
      </header>

      <div className="toolbar">
        <input
          placeholder="Search by name or email"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <button className="btn ghost" onClick={() => void load()}>
          Refresh
        </button>
      </div>

      {error && <div className="alert error">{error}</div>}

      <div className="card">
        <table className="table">
          <thead>
            <tr>
              <th>Name</th>
              <th>Email</th>
              <th>Roles</th>
              <th>Status</th>
              <th>Created</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {users.map((user) => (
              <tr key={user.id}>
                <td>
                  {user.firstName} {user.lastName}
                </td>
                <td>{user.email}</td>
                <td>
                  {user.roles.map((role) => (
                    <span key={role} className={`badge ${role === 'Admin' ? 'ok' : 'idle'}`}>
                      {role}
                    </span>
                  ))}
                </td>
                <td>
                  <span className={`badge ${user.lockedOut ? 'bad' : 'ok'}`}>
                    {user.lockedOut ? 'Locked' : 'Active'}
                  </span>
                </td>
                <td>{formatDate(user.createdAt)}</td>
                <td className="right nowrap">
                  <button
                    className="btn ghost"
                    disabled={busyId === user.id}
                    onClick={() => void toggleAdmin(user)}
                  >
                    {user.roles.includes('Admin') ? 'Make user' : 'Make admin'}
                  </button>
                  <button
                    className="btn ghost danger"
                    disabled={busyId === user.id}
                    onClick={() => void toggleLock(user)}
                  >
                    {user.lockedOut ? 'Unlock' : 'Lock'}
                  </button>
                </td>
              </tr>
            ))}
            {users.length === 0 && (
              <tr>
                <td colSpan={6} className="muted">No accounts found.</td>
              </tr>
            )}
          </tbody>
        </table>
      </div>
    </div>
  )
}
