import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api/client'
import type { OrderSummary } from '../api/types'

export function OrdersPage() {
  const [orders, setOrders] = useState<OrderSummary[]>([])
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    api
      .getMyOrders()
      .then(setOrders)
      .catch((e) => setError(e instanceof Error ? e.message : 'Ошибка'))
  }, [])

  if (error) return <p className="error">{error}</p>

  return (
    <div>
      <h1>Мои заказы</h1>
      {orders.length === 0 ? (
        <p className="muted">Заказов пока нет.</p>
      ) : (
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
                <td>{o.status}</td>
                <td>{o.totalAmount.toLocaleString('ru-RU')} ₽</td>
                <td>
                  <Link to={`/orders/${o.id}`}>Подробнее</Link>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  )
}
