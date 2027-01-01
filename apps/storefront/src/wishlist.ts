import { useState } from 'react'

function getWishlistStorageKey(): string {
  const fromQuery = new URLSearchParams(window.location.search).get('tenant')?.trim().toLowerCase()
  const slug = fromQuery || window.localStorage.getItem('storesuite_storefront_tenant') || 'default'
  return `store_suite.wishlist.${slug}`
}

export type WishlistItem = {
  id: number
  name: string
  imageUrl: string | null
  price: number | null
}

function isWishlistItem(value: unknown): value is WishlistItem {
  if (typeof value !== 'object' || value === null) return false
  const item = value as Record<string, unknown>
  return typeof item.id === 'number'
    && Number.isInteger(item.id)
    && item.id > 0
    && typeof item.name === 'string'
    && (typeof item.imageUrl === 'string' || item.imageUrl === null)
    && (item.price === null || (typeof item.price === 'number' && Number.isFinite(item.price) && item.price >= 0))
}

function readWishlist(): { items: WishlistItem[]; error: string | null } {
  try {
    const stored = sessionStorage.getItem(getWishlistStorageKey())
    if (!stored) return { items: [], error: null }
    const parsed: unknown = JSON.parse(stored)
    if (!Array.isArray(parsed) || !parsed.every(isWishlistItem)) {
      throw new Error('The saved wishlist has an invalid format.')
    }
    return { items: parsed, error: null }
  } catch (error) {
    return {
      items: [],
      error: error instanceof Error ? error.message : 'The saved wishlist could not be read.',
    }
  }
}

export function useWishlist() {
  const [state, setState] = useState(readWishlist)

  function save(items: WishlistItem[]) {
    try {
      sessionStorage.setItem(getWishlistStorageKey(), JSON.stringify(items))
      setState({ items, error: null })
      return true
    } catch (error) {
      setState({
        ...state,
        error: error instanceof Error ? error.message : 'The wishlist could not be saved.',
      })
      return false
    }
  }

  function toggle(item: WishlistItem) {
    if (state.error) return 'Clear the saved wishlist before making changes.'
    const alreadySaved = state.items.some(saved => saved.id === item.id)
    const items = alreadySaved
      ? state.items.filter(saved => saved.id !== item.id)
      : [...state.items, item]
    return save(items) ? null : 'The wishlist could not be saved.'
  }

  function remove(id: number) {
    return save(state.items.filter(item => item.id !== id))
  }

  return {
    ...state,
    count: state.items.length,
    has: (id: number) => state.items.some(item => item.id === id),
    toggle,
    remove,
    clear: () => save([]),
  }
}
