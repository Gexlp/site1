import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getCartId } from '../api/client'
import type { Cart } from '../api/types'

export function CartWidget() {
  const [cart, setCart] = useState<Cart | null>(null)

  const loadCart = useCallback(async () => {
    const cartId = getCartId()
    if (!cartId) return
    try {
      const data = await api.getCart(cartId)
      setCart(data)
    } catch {
      setCart(null)
    }
  }, [])

  useEffect(() => {
    loadCart()
    const handler = () => loadCart()
    window.addEventListener('cart-updated', handler)
    return () => window.removeEventListener('cart-updated', handler)
  }, [loadCart])

  const itemCount = cart?.items.reduce((s, i) => s + i.quantity, 0) ?? 0
  const total = cart?.total ?? 0

  if (itemCount === 0) return null

  return (
    <Link to="/cart" className="cart-widget">
      <span className="cart-widget-count">{itemCount}</span>
      <span className="cart-widget-total">{total.toLocaleString('ru-RU')} ₽</span>
    </Link>
  )
}
