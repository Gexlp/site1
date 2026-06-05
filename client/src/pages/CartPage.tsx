import { useEffect } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api/client'
import { useCart } from '../hooks/useCart'

export function CartPage() {
  const { cart, loading, error, loadCart } = useCart()

  useEffect(() => {
    loadCart()
  }, [loadCart])

  async function updateQty(cartItemId: string, quantity: number) {
    if (!cart) return
    await api.updateCartItem(cart.cartId, cartItemId, quantity)
    await loadCart()
  }

  async function remove(cartItemId: string) {
    if (!cart) return
    await api.removeCartItem(cart.cartId, cartItemId)
    await loadCart()
  }

  if (loading) return <p>Загрузка...</p>
  if (error) return <p className="error">{error}</p>

  if (!cart || cart.items.length === 0) {
    return (
      <p>
        Корзина пуста. <Link to="/">Перейти в каталог</Link>
      </p>
    )
  }

  return (
    <div>
      <h1>Корзина</h1>
      <table className="table">
        <thead>
          <tr>
            <th>Товар</th>
            <th>Цена</th>
            <th>Кол-во</th>
            <th>Сумма</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {cart.items.map((item) => (
            <tr key={item.id}>
              <td>
                <strong>{item.productName}</strong>
                <div className="muted">{item.variantName}</div>
              </td>
              <td>{item.unitPrice.toLocaleString('ru-RU')} ₽</td>
              <td>
                <input
                  type="number"
                  min={1}
                  max={item.stockQuantity}
                  defaultValue={item.quantity}
                  onBlur={(e) => updateQty(item.id, Number(e.target.value))}
                  className="qty-input"
                />
              </td>
              <td>{(item.unitPrice * item.quantity).toLocaleString('ru-RU')} ₽</td>
              <td>
                <button type="button" className="link-btn danger" onClick={() => remove(item.id)}>
                  Удалить
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <div className="cart-footer">
        <h2>Итого: {cart.total.toLocaleString('ru-RU')} ₽</h2>
        <Link to="/checkout" className="btn primary">
          Оформить заказ
        </Link>
      </div>
    </div>
  )
}
