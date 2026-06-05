import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import type { OrderSummary } from '../api/types'

const STATUS_LABELS: Record<string, string> = {
  Submitted: 'Принят',
  Processing: 'В обработке',
  Shipped: 'Отправлен',
  Completed: 'Выполнен',
  Cancelled: 'Отменён',
}

function statusLabel(s: string) {
  return STATUS_LABELS[s] ?? s
}

function OrdersTable({ orders }: { orders: OrderSummary[] }) {
  if (orders.length === 0) {
    return <p className="muted">Заказов пока нет.</p>
  }
  return (
    <table className="table">
      <thead>
        <tr>
          <th>№</th>
          <th>Дата</th>
          <th>Статус</th>
          <th>Сумма</th>
          <th />
        </tr>
      </thead>
      <tbody>
        {orders.map((o) => (
          <tr key={o.id}>
            <td>{o.id.slice(0, 8)}…</td>
            <td>{new Date(o.createdAt).toLocaleString('ru-RU')}</td>
            <td>{statusLabel(o.status)}</td>
            <td>{o.totalAmount.toLocaleString('ru-RU')} ₽</td>
            <td>
              <Link to={`/orders/${o.id}`}>Подробнее</Link>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

export function ProfilePage() {
  const { auth, isLoading: authLoading } = useAuth()
  const [orders, setOrders] = useState<OrderSummary[]>([])
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (authLoading || !auth) return

    api
      .getMyOrders()
      .then(setOrders)
      .catch((e) => setError(e instanceof Error ? e.message : 'Ошибка загрузки'))
  }, [auth, authLoading])

  if (authLoading) return <p>Загрузка...</p>
  if (error) return <p className="error">{error}</p>

  if (!auth) {
    return (
      <div>
        <h1>Личный кабинет</h1>
        <p>
          <Link to="/login">Войдите</Link> или <Link to="/register">зарегистрируйтесь</Link>,
          чтобы отслеживать заказы.
        </p>
      </div>
    )
  }

  return (
    <div>
      <h1>Личный кабинет</h1>

      <div className="card" style={{ marginBottom: '1.5rem', padding: '1rem' }}>
        <p>
          <strong>{auth.displayName ?? auth.email}</strong>
        </p>
        <p className="muted small">{auth.email}</p>
      </div>

      <h2>Мои заказы</h2>
      <OrdersTable orders={orders} />
    </div>
  )
}
