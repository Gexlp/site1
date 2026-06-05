import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { useCart } from '../hooks/useCart'

export function CheckoutPage() {
  const { auth } = useAuth()
  const { cart, loadCart, loading, error } = useCart()
  const navigate = useNavigate()
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const [customerName, setCustomerName] = useState(auth?.displayName ?? '')
  const [customerEmail, setCustomerEmail] = useState(auth?.email ?? '')
  const [shippingAddress, setShippingAddress] = useState('')
  const [shippingMethod, setShippingMethod] = useState('courier')
  const [comment, setComment] = useState('')

  useEffect(() => {
    loadCart()
  }, [loadCart])

  useEffect(() => {
    if (auth) {
      setCustomerEmail(auth.email)
      if (auth.displayName) setCustomerName(auth.displayName)
    }
  }, [auth])

  if (!auth) {
    return (
      <div className="auth-form">
        <h1>Оформление заказа</h1>
        <p>
          Для оформления заказа необходимо <Link to="/register?returnUrl=/checkout">зарегистрироваться</Link>{' '}
          или <Link to="/login?returnUrl=/checkout">войти</Link>.
        </p>
      </div>
    )
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!cart || cart.items.length === 0) return
    setSubmitting(true)
    setSubmitError(null)
    try {
      const { orderId } = await api.createOrder({
        cartId: cart.cartId,
        customerName,
        customerEmail,
        shippingAddress,
        shippingMethod: shippingMethod === 'pickup' ? 'Самовывоз' : 'Курьер',
        comment: comment || undefined,
      })

      navigate(`/orders/${orderId}`)
    } catch (err) {
      setSubmitError(err instanceof Error ? err.message : 'Ошибка оформления')
    } finally {
      setSubmitting(false)
    }
  }

  if (loading) return <p>Загрузка...</p>
  if (error) return <p className="error">{error}</p>
  if (!cart || cart.items.length === 0) {
    return (
      <p>
        Корзина пуста. <Link to="/cart">В корзину</Link>
      </p>
    )
  }

  return (
    <div className="checkout">
      <h1>Оформление заказа</h1>
      <div className="checkout-grid">
        <form onSubmit={handleSubmit} className="stack">
          {submitError && <p className="error">{submitError}</p>}
          <label>
            Имя
            <input value={customerName} onChange={(e) => setCustomerName(e.target.value)} required />
          </label>
          <label>
            Email
            <input
              type="email"
              value={customerEmail}
              onChange={(e) => setCustomerEmail(e.target.value)}
              required
            />
          </label>
          <label>
            Адрес доставки
            <textarea
              value={shippingAddress}
              onChange={(e) => setShippingAddress(e.target.value)}
              required
              rows={3}
            />
          </label>
          <label>
            Способ доставки
            <select value={shippingMethod} onChange={(e) => setShippingMethod(e.target.value)}>
              <option value="courier">Курьер</option>
              <option value="pickup">Самовывоз</option>
            </select>
          </label>
          <label>
            Комментарий
            <textarea value={comment} onChange={(e) => setComment(e.target.value)} rows={2} />
          </label>
          <button type="submit" className="btn primary" disabled={submitting}>
            {submitting ? 'Отправка...' : 'Подтвердить заказ'}
          </button>
          <p className="muted small">Оплата не подключена — заказ сохраняется для обработки.</p>
        </form>

        <aside className="summary card">
          <h2>Ваш заказ</h2>
          <ul className="summary-list">
            {cart.items.map((i) => (
              <li key={i.id}>
                <span>
                  {i.productName} × {i.quantity}
                </span>
                <span>{(i.unitPrice * i.quantity).toLocaleString('ru-RU')} ₽</span>
              </li>
            ))}
          </ul>
          <p className="price total">Итого: {cart.total.toLocaleString('ru-RU')} ₽</p>
        </aside>
      </div>
    </div>
  )
}
