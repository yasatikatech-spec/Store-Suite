import { useState } from 'react'

function getCartStorageKey(): string {
  const fromQuery = new URLSearchParams(window.location.search).get('tenant')?.trim().toLowerCase()
  const slug = fromQuery || window.localStorage.getItem('storesuite_storefront_tenant') || 'default'
  return `store_suite.cart.${slug}`
}

export type CartLine = {
  productItemId: number
  quantity: number
  name: string
  imageUrl: string | null
  unitPrice: number
  quantityInStock: number
}

type CartState = {
  lines: CartLine[]
  error: string | null
}

type CartProduct = {
  id: number
  name: string
  imageUrls: string[]
  price: number | null
  quantityInStock: number
  isOutOfStock: boolean
}

function isCartLine(value: unknown): value is CartLine {
  if (typeof value !== 'object' || value === null) return false
  const line = value as Record<string, unknown>
  return typeof line.productItemId === 'number'
    && Number.isInteger(line.productItemId)
    && line.productItemId > 0
    && typeof line.quantity === 'number'
    && Number.isInteger(line.quantity)
    && line.quantity > 0
    && typeof line.name === 'string'
    && (typeof line.imageUrl === 'string' || line.imageUrl === null)
    && typeof line.unitPrice === 'number'
    && Number.isFinite(line.unitPrice)
    && line.unitPrice >= 0
    && typeof line.quantityInStock === 'number'
    && Number.isInteger(line.quantityInStock)
    && line.quantityInStock >= 0
}

function readCart(): CartState {
  try {
    const stored = sessionStorage.getItem(getCartStorageKey())
    if (!stored) return { lines: [], error: null }

    const parsed: unknown = JSON.parse(stored)
    if (!Array.isArray(parsed)) throw new Error('The saved cart has an invalid format.')

    const lines = parsed.map((entry: unknown): CartLine => {
      if (!isCartLine(entry)) throw new Error('The saved cart has an invalid item.')
      return entry
    })

    return { lines, error: null }
  } catch (error) {
    return {
      lines: [],
      error: error instanceof Error ? error.message : 'The saved cart could not be read.',
    }
  }
}

export function useCart() {
  const [state, setState] = useState(readCart)

  function save(lines: CartLine[]) {
    try {
      sessionStorage.setItem(getCartStorageKey(), JSON.stringify(lines))
      setState({ lines, error: null })
      return true
    } catch (error) {
      setState({
        ...state,
        error: error instanceof Error ? error.message : 'The cart could not be saved.',
      })
      return false
    }
  }

  function add(product: CartProduct, quantity: number) {
    if (state.error) return 'Clear the saved cart before adding items.'
    if (!Number.isInteger(quantity) || quantity <= 0) return 'Enter a quantity of at least 1.'
    if (product.price === null || product.isOutOfStock) return 'This item is currently unavailable.'

    const existing = state.lines.find(line => line.productItemId === product.id)
    const newQuantity = (existing?.quantity ?? 0) + quantity
    if (newQuantity > product.quantityInStock) return `Only ${product.quantityInStock} available.`

    const line: CartLine = {
      productItemId: product.id,
      quantity: newQuantity,
      name: product.name,
      imageUrl: product.imageUrls[0] ?? null,
      unitPrice: product.price,
      quantityInStock: product.quantityInStock,
    }
    const lines = existing
      ? state.lines.map(current => current.productItemId === product.id ? line : current)
      : [...state.lines, line]

    return save(lines) ? null : 'The cart could not be saved.'
  }

  function setQuantity(productItemId: number, quantity: number) {
    if (!Number.isInteger(quantity) || quantity < 1) return 'Enter a quantity of at least 1.'
    const line = state.lines.find(item => item.productItemId === productItemId)
    if (!line) return 'This item is no longer in the cart.'
    if (quantity > line.quantityInStock) return `Only ${line.quantityInStock} available.`
    const lines = state.lines.map(item => item.productItemId === productItemId ? { ...item, quantity } : item)
    return save(lines) ? null : 'The cart could not be saved.'
  }

  function remove(productItemId: number) {
    return save(state.lines.filter(line => line.productItemId !== productItemId))
  }

  function clear() {
    return save([])
  }

  return {
    ...state,
    count: state.lines.reduce((total, line) => total + line.quantity, 0),
    subtotal: state.lines.reduce((total, line) => total + line.unitPrice * line.quantity, 0),
    add,
    setQuantity,
    remove,
    clear,
  }
}
