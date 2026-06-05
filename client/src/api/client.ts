import type {
  AuthResponse,
  Cart,
  Category,
  OrderDetail,
  OrderSummary,
  ProductDetail,
  ProductListItem,
  UserProfile,
} from './types'

const AUTH_KEY = 'ecomm_auth'
const CART_KEY = 'ecomm_cart_id'

export class ApiError extends Error {
  constructor(message: string) {
    super(message)
    this.name = 'ApiError'
  }
}

function getToken(): string | null {
  const raw = localStorage.getItem(AUTH_KEY)
  if (!raw) return null
  try {
    return (JSON.parse(raw) as AuthResponse).token
  } catch {
    return null
  }
}

export function getStoredAuth(): AuthResponse | null {
  const raw = localStorage.getItem(AUTH_KEY)
  if (!raw) return null
  try {
    return JSON.parse(raw) as AuthResponse
  } catch {
    return null
  }
}

export function setStoredAuth(auth: AuthResponse | null) {
  if (auth) {
    localStorage.setItem(AUTH_KEY, JSON.stringify(auth))
  } else {
    localStorage.removeItem(AUTH_KEY)
  }
}

export function getCartId(): string | null {
  return localStorage.getItem(CART_KEY)
}

export function setCartId(id: string | null) {
  if (id) localStorage.setItem(CART_KEY, id)
  else localStorage.removeItem(CART_KEY)
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const headers = new Headers(init?.headers)
  if (!headers.has('Content-Type') && init?.body) {
    headers.set('Content-Type', 'application/json')
  }

  const token = getToken()
  if (token) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  const response = await fetch(path, { ...init, headers })

  if (!response.ok) {
    let message = response.statusText
    try {
      const body = (await response.json()) as { error?: string }
      if (body.error) message = body.error
    } catch {
      /* ignore */
    }
    throw new ApiError(message)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

export const api = {
  getCategories: () => request<Category[]>('/api/categories'),

  getProducts: (categoryId?: string, search?: string) => {
    const params = new URLSearchParams()
    if (categoryId) params.set('categoryId', categoryId)
    if (search) params.set('search', search)
    const q = params.toString()
    return request<ProductListItem[]>(`/api/products${q ? `?${q}` : ''}`)
  },

  getProduct: (slug: string) => request<ProductDetail>(`/api/products/${slug}`),

  ensureCart: async (existingId?: string | null) => {
    const params = existingId ? `?cartId=${existingId}` : ''
    const { cartId } = await request<{ cartId: string }>(`/api/cart${params}`, { method: 'POST' })
    setCartId(cartId)
    return cartId
  },

  mergeCart: async (guestCartId: string) => {
    const { cartId } = await request<{ cartId: string }>(
      `/api/cart/merge?guestCartId=${guestCartId}`,
      { method: 'POST' },
    )
    setCartId(cartId)
    return cartId
  },

  getCart: (cartId: string) => request<Cart>(`/api/cart/${cartId}`),

  addToCart: (cartId: string, variantId: string, quantity: number) =>
    request<void>(`/api/cart/${cartId}/items`, {
      method: 'POST',
      body: JSON.stringify({ variantId, quantity }),
    }),

  updateCartItem: (cartId: string, cartItemId: string, quantity: number) =>
    request<void>(`/api/cart/${cartId}/items/${cartItemId}`, {
      method: 'PUT',
      body: JSON.stringify({ quantity }),
    }),

  removeCartItem: (cartId: string, cartItemId: string) =>
    request<void>(`/api/cart/${cartId}/items/${cartItemId}`, { method: 'DELETE' }),

  createOrder: (body: {
    cartId: string
    customerName: string
    customerEmail: string
    shippingAddress: string
    shippingMethod: string
    comment?: string
  }) =>
    request<{ orderId: string }>('/api/orders', {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  getOrder: (id: string) => request<OrderDetail>(`/api/orders/${id}`),

  getMyOrders: () => request<OrderSummary[]>('/api/orders/my'),

  getGuestOrders: (ids: string[]) =>
    request<OrderSummary[]>('/api/orders/guest-list', {
      method: 'POST',
      body: JSON.stringify(ids),
    }),

  login: (email: string, password: string) =>
    request<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }),

  register: (email: string, password: string, displayName: string) =>
    request<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({ email, password, displayName }),
    }),

  me: () => request<UserProfile>('/api/auth/me'),
}
