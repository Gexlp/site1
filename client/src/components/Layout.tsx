import { Link, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { CartWidget } from './CartWidget'

export function Layout() {
  const { auth, logout } = useAuth()

  return (
    <div className="app">
      <header className="header">
        <Link to="/" className="brand">
          ECommerce Shop
        </Link>
        <nav className="nav">
          <Link to="/">Каталог</Link>
          <Link to="/cart">Корзина</Link>
          <CartWidget />
          {auth ? (
            <>
              <Link to="/profile" className="user-link">{auth.displayName ?? auth.email}</Link>
              <button type="button" className="link-btn" onClick={logout}>
                Выход
              </button>
            </>
          ) : (
            <>
              <Link to="/login">Вход</Link>
              <Link to="/register">Регистрация</Link>
            </>
          )}
        </nav>
      </header>
      <main className="main">
        <Outlet />
      </main>
    </div>
  )
}
