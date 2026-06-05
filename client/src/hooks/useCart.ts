import { useCallback, useState } from 'react'
import { api, getCartId } from '../api/client'
import type { Cart } from '../api/types'

export function useCart() {
  const [cart, setCart] = useState<Cart | null>(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const loadCart = useCallback(async () => {
    setLoading(true)
    setError(null)
    try {
      const cartId = await api.ensureCart(getCartId())
      const data = await api.getCart(cartId)
      setCart(data)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка загрузки корзины')
    } finally {
      setLoading(false)
    }
  }, [])

  return { cart, loading, error, loadCart, setCart }
}
