import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from './AuthContext'

const links = [
  { to: '/', label: 'Overview', end: true },
  { to: '/documents', label: 'Documents' },
  { to: '/sessions', label: 'Conversations' },
  { to: '/users', label: 'Users' },
]

export function Layout() {
  const { session, logout } = useAuth()

  return (
    <div className="shell">
      <aside className="sidebar">
        <div className="brand">
          <span className="brand-mark">CS</span>
          <div>
            <strong>Support Platform</strong>
            <small>Admin console</small>
          </div>
        </div>

        <nav>
          {links.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.end}
              className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}
            >
              {link.label}
            </NavLink>
          ))}
        </nav>

        <div className="sidebar-footer">
          <div className="who">
            <strong>
              {session?.firstName} {session?.lastName}
            </strong>
            <small>{session?.email}</small>
          </div>
          <button className="btn ghost" onClick={() => void logout()}>
            Sign out
          </button>
        </div>
      </aside>

      <main className="content">
        <Outlet />
      </main>
    </div>
  )
}
