import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export function RegisterPage() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const returnUrl = searchParams.get('returnUrl')
  const [error, setError] = useState<string | null>(null)

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    setError(null)
    const fd = new FormData(e.currentTarget)
    try {
      await register(
        fd.get('email')!.toString(),
        fd.get('password')!.toString(),
        fd.get('displayName')!.toString(),
      )
      navigate(searchParams.get('returnUrl') ?? '/')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Ошибка регистрации')
    }
  }

  return (
    <div className="auth-form">
      <h1>Регистрация</h1>
      {error && <p className="error">{error}</p>}
      <form onSubmit={handleSubmit} className="stack">
        <label>
          Имя
          <input name="displayName" required />
        </label>
        <label>
          Email
          <input name="email" type="email" required />
        </label>
        <label>
          Пароль
          <input name="password" type="password" minLength={8} required />
        </label>
        <button type="submit" className="btn primary">
          Создать аккаунт
        </button>
      </form>
      <p>
        Уже есть аккаунт?{' '}
        <Link to={`/login${returnUrl ? `?returnUrl=${returnUrl}` : ''}`}>Войти</Link>
      </p>
    </div>
  )
}
