import { useCallback, useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api, getCartId } from '../api/client'
import type { Category, ProductListItem } from '../api/types'

export function CatalogPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [categories, setCategories] = useState<Category[]>([])
  const [products, setProducts] = useState<ProductListItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [adding, setAdding] = useState<string | null>(null)
  const [cartVariantIds, setCartVariantIds] = useState<Set<string>>(new Set())

  const categoryId = searchParams.get('categoryId') ?? ''
  const search = searchParams.get('search') ?? ''

  const loadCartVariantIds = useCallback(async () => {
    const cartId = getCartId()
    if (!cartId) {
      setCartVariantIds(new Set())
      return
    }
    try {
      const cart = await api.getCart(cartId)
      setCartVariantIds(new Set(cart.items.map((i) => i.variantId)))
    } catch {
      setCartVariantIds(new Set())
    }
  }, [])

  useEffect(() => {
    api.getCategories().then(setCategories).catch(() => {})
  }, [])

  useEffect(() => {
    setLoading(true)
    setError(null)
    api
      .getProducts(categoryId || undefined, search || undefined)
      .then(setProducts)
      .catch((e) => setError(e instanceof Error ? e.message : 'Ошибка'))
      .finally(() => setLoading(false))
  }, [categoryId, search])

  useEffect(() => {
    loadCartVariantIds()
    const handler = () => loadCartVariantIds()
    window.addEventListener('cart-updated', handler)
    return () => window.removeEventListener('cart-updated', handler)
  }, [loadCartVariantIds])

  async function quickAdd(productId: string, variantId: string) {
    setAdding(productId)
    try {
      const cartId = await api.ensureCart(getCartId())
      await api.addToCart(cartId, variantId, 1)
      setCartVariantIds((prev) => new Set(prev).add(variantId))
      window.dispatchEvent(new CustomEvent('cart-updated'))
    } catch {
      /* ignore */
    } finally {
      setAdding(null)
    }
  }

  function isInCart(firstVariantId: string | null) {
    return firstVariantId && cartVariantIds.has(firstVariantId)
  }

  return (
    <div>
      <h1>Каталог</h1>

      <form
        className="filters"
        onSubmit={(e) => {
          e.preventDefault()
          const fd = new FormData(e.currentTarget)
          const next = new URLSearchParams()
          const cat = fd.get('categoryId')?.toString()
          const q = fd.get('search')?.toString()
          if (cat) next.set('categoryId', cat)
          if (q) next.set('search', q)
          setSearchParams(next)
        }}
      >
        <select name="categoryId" defaultValue={categoryId}>
          <option value="">Все категории</option>
          {categories.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
        <input name="search" type="search" placeholder="Поиск..." defaultValue={search} />
        <button type="submit">Найти</button>
      </form>

      {loading && <p>Загрузка...</p>}
      {error && <p className="error">{error}</p>}

      <div className="grid">
        {products.map((p) => (
          <article key={p.id} className="card">
            {p.primaryImageUrl ? (
              <img src={p.primaryImageUrl} alt={p.name} />
            ) : (
              <div className="img-placeholder">Нет фото</div>
            )}
            <div className="card-body">
              <p className="muted">{p.categoryName}</p>
              <h2>{p.name}</h2>
              <p className="price">от {p.minPrice.toLocaleString('ru-RU')} ₽</p>
              <div className="btn-row">
                <Link to={`/product/${p.slug}`} className="btn">
                  Подробнее
                </Link>
                {p.firstVariantId && isInCart(p.firstVariantId) ? (
                  <Link to="/cart" className="btn primary">
                    В корзине
                  </Link>
                ) : p.firstVariantId ? (
                  <button
                    type="button"
                    className="btn primary"
                    disabled={adding === p.id}
                    onClick={() => quickAdd(p.id, p.firstVariantId!)}
                  >
                    {adding === p.id ? '...' : 'В корзину'}
                  </button>
                ) : null}
              </div>
            </div>
          </article>
        ))}
      </div>

      {!loading && products.length === 0 && <p className="muted">Товары не найдены.</p>}
    </div>
  )
}
