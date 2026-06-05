import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react'
import { api, getCartId, getStoredAuth, setCartId, setStoredAuth } from '../api/client'
import type { AuthResponse } from '../api/types'

type AuthContextValue = {
  auth: AuthResponse | null
  isLoading: boolean
  login: (email: string, password: string) => Promise<AuthResponse>
  register: (email: string, password: string, displayName: string) => Promise<AuthResponse>
  logout: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

async function afterAuthSuccess(auth: AuthResponse) {
  setStoredAuth(auth)
  const guestCartId = getCartId()
  if (guestCartId) {
    try {
      await api.mergeCart(guestCartId)
      window.dispatchEvent(new Event('cart-updated'))
    } catch {
      await api.ensureCart()
      window.dispatchEvent(new Event('cart-updated'))
    }
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [auth, setAuth] = useState<AuthResponse | null>(() => getStoredAuth())
  const [isLoading, setIsLoading] = useState(true)

  useEffect(() => {
    const stored = getStoredAuth()
    if (!stored) {
      setIsLoading(false)
      return
    }

    api
      .me()
      .then(() => setAuth(stored))
      .catch(() => {
        setStoredAuth(null)
        setAuth(null)
      })
      .finally(() => setIsLoading(false))
  }, [])

  const login = useCallback(async (email: string, password: string) => {
    const response = await api.login(email, password)
    setAuth(response)
    setStoredAuth(response)
    await afterAuthSuccess(response)
    return response
  }, [])

  const register = useCallback(async (email: string, password: string, displayName: string) => {
    const response = await api.register(email, password, displayName)
    setAuth(response)
    setStoredAuth(response)
    await afterAuthSuccess(response)
    return response
  }, [])

  const logout = useCallback(() => {
    setStoredAuth(null)
    setAuth(null)
    setCartId(null)
  }, [])

  const value = useMemo(
    () => ({ auth, isLoading, login, register, logout }),
    [auth, isLoading, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}
