import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import { auth, clearSession, loadSession, saveSession, type StoredSession } from '../lib/api'

interface AuthContextValue {
  session: StoredSession | null
  login: (email: string, password: string) => Promise<void>
  logout: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<StoredSession | null>(() => loadSession())

  const login = useCallback(async (email: string, password: string) => {
    const next = await auth.login(email, password)
    saveSession(next)
    setSession(next)
  }, [])

  const logout = useCallback(async () => {
    await auth.logout()
    clearSession()
    setSession(null)
  }, [])

  const value = useMemo(() => ({ session, login, logout }), [session, login, logout])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside AuthProvider')
  return context
}
