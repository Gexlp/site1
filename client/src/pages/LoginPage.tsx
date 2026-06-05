import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

function decodeToken(token: string): Record<string, unknown> | null {
  try {
    const payload = token.split('.')[1]
    return JSON.parse(atob(payload))
  } catch {
    return null
  }
}

function hasAdminRole(token: string): boolean {
  const payload = decodeToken(token)
  if (!payload) return false
  const role = payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']
  if (Array.isArray(role)) return role.includes('Admin')
  return role === 'Admin'
}

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  const returnUrl = searchParams.get('returnUrl') ?? '/'

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    setError(null)
    setLoading(true)
    const fd = new FormData(e.currentTarget)
    const email = fd.get('email')!.toString()
    const password = fd.get('password')!.toString()

    try {
      const response = await login(email, password)

      if (hasAdminRole(response.token)) {
        await fetch(`/api/auth/sso`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ token: response.token }),
          credentials: 'include',
        })
        window.location.href = '/admin'
      } else {
        navigate(returnUrl)
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Ошибка входа')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="auth-form">
      <h1>Вход</h1>

      {error && <p className="error">{error}</p>}
      <form onSubmit={handleSubmit} className="stack">
        <label>
          Email
          <input name="email" type="email" required />
        </label>
        <label>
          Пароль
          <input name="password" type="password" required />
        </label>
        <button type="submit" className="btn primary" disabled={loading}>
          {loading ? 'Вход...' : 'Войти'}
        </button>
      </form>
      <p>
        Нет аккаунта?{' '}
        <Link to={`/register${returnUrl !== '/' ? `?returnUrl=${returnUrl}` : ''}`}>
          Зарегистрироваться
        </Link>
      </p>
    </div>
  )
}
