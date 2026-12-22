import { useEffect, useState } from 'react'
import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from './AuthContext'

const links = [
  { to: '/', label: 'Overview', icon: '▦', end: true },
  { to: '/documents', label: 'Documents', icon: '▤' },
  { to: '/sessions', label: 'Conversations', icon: '◷' },
  { to: '/users', label: 'Users', icon: '♙' },
]

type Theme = 'light' | 'dark'

export function Layout() {
  const { session, logout } = useAuth()
  const [theme, setTheme] = useState<Theme>(() =>
    localStorage.getItem('admin-theme') === 'dark' ? 'dark' : 'light',
  )

  useEffect(() => {
    document.documentElement.dataset.theme = theme
    localStorage.setItem('admin-theme', theme)
  }, [theme])

  return (
    <div className="shell">
      <aside className="sidebar">
        <div className="brand">
          <span className="brand-mark" aria-hidden="true">CS</span>
          <div>
            <strong>Support Platform</strong>
            <small>Admin console</small>
          </div>
        </div>

        <nav aria-label="Main navigation">
          {links.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.end}
              className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}
            >
              <span className="nav-icon" aria-hidden="true">{link.icon}</span>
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
        <header className="topbar">
          <div>
            <span className="topbar-kicker">SUPPORT PLATFORM</span>
            <strong className="topbar-title">Admin workspace</strong>
          </div>
          <div className="topbar-actions">
            <button
              className="theme-toggle"
              type="button"
              aria-label={`Switch to ${theme === 'light' ? 'dark' : 'light'} theme`}
              aria-pressed={theme === 'dark'}
              onClick={() => setTheme((current) => (current === 'light' ? 'dark' : 'light'))}
            >
              <span className="theme-icon" aria-hidden="true">{theme === 'light' ? '☾' : '☀'}</span>
              {theme === 'light' ? 'Dark theme' : 'Light theme'}
            </button>
          </div>
        </header>
        <div className="page-wrap">
          <Outlet />
        </div>
      </main>
    </div>
  )
}
