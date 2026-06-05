import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api, getCartId } from '../api/client'
import type { ProductDetail } from '../api/types'

export function ProductPage() {
  const { slug = '' } = useParams()
  const [product, setProduct] = useState<ProductDetail | null>(null)
  const [selectedImage, setSelectedImage] = useState(0)
  const [variantId, setVariantId] = useState('')
  const [quantity, setQuantity] = useState(1)
  const [error, setError] = useState<string | null>(null)
  const [adding, setAdding] = useState(false)
  const [cartVariantIds, setCartVariantIds] = useState<Set<string>>(new Set())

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
    api
      .getProduct(slug)
      .then((p) => {
        setProduct(p)
        if (p.variants.length > 0) setVariantId(p.variants[0].id)
      })
      .catch((e) => setError(e instanceof Error ? e.message : 'Товар не найден'))
  }, [slug])

  useEffect(() => {
    loadCartVariantIds()
    const handler = () => loadCartVariantIds()
    window.addEventListener('cart-updated', handler)
    return () => window.removeEventListener('cart-updated', handler)
  }, [loadCartVariantIds])

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!product) return
    setAdding(true)
    setError(null)
    try {
      const cartId = await api.ensureCart(getCartId())
      await api.addToCart(cartId, variantId, quantity)
      setCartVariantIds((prev) => new Set(prev).add(variantId))
      window.dispatchEvent(new CustomEvent('cart-updated'))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Не удалось добавить')
    } finally {
      setAdding(false)
    }
  }

  if (error && !product) {
    return (
      <p>
        {error}. <Link to="/">В каталог</Link>
      </p>
    )
  }

  if (!product) return <p>Загрузка...</p>

  const images = product.images.length > 0
    ? product.images
    : null
  const current = images?.[selectedImage]
  const selectedInCart = variantId && cartVariantIds.has(variantId)

  return (
    <div className="product-page">
      <div className="product-media">
        {current ? (
          <img src={current.url} alt={product.name} className="main-image" />
        ) : (
          <div className="img-placeholder large">Нет изображения</div>
        )}
        {images && images.length > 1 && (
          <div className="thumbnails">
            {images.map((img, i) => (
              <button
                key={img.id}
                className={`thumb ${i === selectedImage ? 'active' : ''}`}
                onClick={() => setSelectedImage(i)}
              >
                <img src={img.url} alt="" />
              </button>
            ))}
          </div>
        )}
      </div>
      <div>
        <p className="muted">{product.categoryName}</p>
        <h1>{product.name}</h1>
        <p>{product.description}</p>

        {error && <p className="error">{error}</p>}

        <form onSubmit={handleSubmit} className="stack">
          <label>
            Вариант
            <select value={variantId} onChange={(e) => setVariantId(e.target.value)} required>
              {product.variants.map((v) => (
                <option key={v.id} value={v.id}>
                  {v.name} — {v.price.toLocaleString('ru-RU')} ₽ (в наличии: {v.stockQuantity})
                </option>
              ))}
            </select>
          </label>
          <label>
            Количество
            <input
              type="number"
              min={1}
              value={quantity}
              onChange={(e) => setQuantity(Number(e.target.value))}
            />
          </label>
          {selectedInCart ? (
            <Link to="/cart" className="btn primary">
              В корзине
            </Link>
          ) : (
            <button type="submit" className="btn primary" disabled={adding}>
              {adding ? 'Добавляем...' : 'В корзину'}
            </button>
          )}
        </form>
      </div>
    </div>
  )
}
