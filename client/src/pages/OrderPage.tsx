import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api } from '../api/client'
import type { OrderDetail } from '../api/types'

export function OrderPage() {
  const { id = '' } = useParams()
  const [order, setOrder] = useState<OrderDetail | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    api
      .getOrder(id)
      .then(setOrder)
      .catch((e) => setError(e instanceof Error ? e.message : 'Заказ не найден'))
  }, [id])

  if (error) return <p className="error">{error}</p>
  if (!order) return <p>Загрузка...</p>

  return (
    <div>
      <div className="success-banner">Заказ принят</div>
      <h1>Заказ {order.id.slice(0, 8)}…</h1>
      <p className="muted">
        {new Date(order.createdAt).toLocaleString('ru-RU')} · {order.status}
      </p>

      <dl className="details">
        <dt>Клиент</dt>
        <dd>
          {order.customerName} ({order.customerEmail})
        </dd>
        <dt>Доставка</dt>
        <dd>
          {order.shippingMethod} — {order.shippingAddress}
        </dd>
      </dl>

      <table className="table">
        <thead>
          <tr>
            <th>SKU</th>
            <th>Товар</th>
            <th>Цена</th>
            <th>Кол-во</th>
            <th>Сумма</th>
          </tr>
        </thead>
        <tbody>
          {order.lines.map((line) => (
            <tr key={line.sku + line.variantName}>
              <td>{line.sku}</td>
              <td>
                {line.productName} ({line.variantName})
              </td>
              <td>{line.unitPrice.toLocaleString('ru-RU')} ₽</td>
              <td>{line.quantity}</td>
              <td>{line.lineTotal.toLocaleString('ru-RU')} ₽</td>
            </tr>
          ))}
        </tbody>
      </table>

      <p className="price total">Итого: {order.totalAmount.toLocaleString('ru-RU')} ₽</p>
      <Link to="/" className="btn">
        В каталог
      </Link>
    </div>
  )
}
