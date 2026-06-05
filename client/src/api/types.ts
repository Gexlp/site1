export type Category = {
  id: string
  name: string
  slug: string
}

export type ProductListItem = {
  id: string
  name: string
  slug: string
  categoryName: string
  minPrice: number
  primaryImageUrl: string | null
  firstVariantId: string | null
}

export type ProductVariant = {
  id: string
  sku: string
  name: string
  price: number
  stockQuantity: number
}

export type ProductImage = {
  id: string
  url: string
  isPrimary: boolean
}

export type ProductDetail = {
  id: string
  name: string
  slug: string
  description: string | null
  categoryName: string
  images: ProductImage[]
  variants: ProductVariant[]
}

export type CartItem = {
  id: string
  variantId: string
  productName: string
  variantName: string
  unitPrice: number
  quantity: number
  stockQuantity: number
  imageUrl: string | null
}

export type Cart = {
  cartId: string
  items: CartItem[]
  total: number
}

export type OrderLine = {
  sku: string
  productName: string
  variantName: string
  unitPrice: number
  quantity: number
  lineTotal: number
}

export type OrderDetail = {
  id: string
  createdAt: string
  status: string
  customerName: string
  customerEmail: string
  shippingAddress: string
  shippingMethod: string
  comment: string | null
  totalAmount: number
  lines: OrderLine[]
}

export type OrderSummary = {
  id: string
  createdAt: string
  status: string
  totalAmount: number
  itemCount: number
}

export type AuthResponse = {
  token: string
  expiresAt: string
  email: string
  displayName: string | null
}

export type UserProfile = {
  id: string
  email: string
  displayName: string | null
}
