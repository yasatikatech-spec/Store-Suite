import { useEffect, useMemo, useRef, useState } from 'react'
import { currency } from '../api'

export type SellableBatchOption = {
  id: number
  productItemName: string
  productItemSku: string
  productBarcode?: string | null
  batchNumber: string
  quantityRemaining: number
  unitPrice: number
  gstRate?: number
}

export type ProductOption = {
  id: number
  name: string
  sku: string
}

type AutocompleteProps<T extends { id: number }> = {
  items: T[]
  value: string
  onSelect: (item: T | null) => void
  getLabel: (item: T) => string
  getTitle: (item: T) => string
  getSubtext: (item: T) => string
  getPrice?: (item: T) => number | undefined
  matchesFilter: (item: T, q: string) => boolean
  placeholder: string
  ariaLabel: string
}

function EntityAutocomplete<T extends { id: number }>({
  items,
  value,
  onSelect,
  getLabel,
  getTitle,
  getSubtext,
  getPrice,
  matchesFilter,
  placeholder,
  ariaLabel,
}: AutocompleteProps<T>) {
  const selected = useMemo(
    () => items.find((x) => String(x.id) === value) ?? null,
    [items, value],
  )

  const [draftQuery, setDraftQuery] = useState<string | null>(null)
  const [open, setOpen] = useState(false)
  const [activeIndex, setActiveIndex] = useState(0)
  const wrapRef = useRef<HTMLDivElement>(null)
  const inputRef = useRef<HTMLInputElement>(null)

  const query = draftQuery ?? (selected ? getLabel(selected) : '')

  useEffect(() => {
    function handleOutside(e: MouseEvent) {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpen(false)
        setDraftQuery(null)
      }
    }
    document.addEventListener('mousedown', handleOutside)
    return () => document.removeEventListener('mousedown', handleOutside)
  }, [])

  const matches = useMemo(() => {
    const q = query.trim().toLowerCase()
    if (!q || (selected && query === getLabel(selected))) {
      return items.slice(0, 12)
    }
    return items.filter((item) => matchesFilter(item, q)).slice(0, 12)
  }, [items, query, selected, getLabel, matchesFilter])

  function choose(item: T) {
    setDraftQuery(null)
    setOpen(false)
    onSelect(item)
  }

  return (
    <div className="autocomplete-wrap" ref={wrapRef}>
      <div className="autocomplete-input-row">
        <input
          ref={inputRef}
          type="text"
          role="combobox"
          aria-expanded={open}
          aria-autocomplete="list"
          aria-label={ariaLabel}
          placeholder={placeholder}
          value={query}
          onFocus={() => {
            setOpen(true)
            setActiveIndex(0)
          }}
          onChange={(e) => {
            setDraftQuery(e.target.value)
            setOpen(true)
            setActiveIndex(0)
            if (selected) onSelect(null)
          }}
          onKeyDown={(e) => {
            if (!open && (e.key === 'ArrowDown' || e.key === 'ArrowUp')) {
              setOpen(true)
              return
            }
            if (!open) return
            if (e.key === 'ArrowDown') {
              e.preventDefault()
              setActiveIndex((i) => (matches.length ? (i + 1) % matches.length : 0))
            } else if (e.key === 'ArrowUp') {
              e.preventDefault()
              setActiveIndex((i) => (matches.length ? (i - 1 + matches.length) % matches.length : 0))
            } else if (e.key === 'Enter' && matches[activeIndex]) {
              e.preventDefault()
              choose(matches[activeIndex])
            } else if (e.key === 'Escape') {
              setOpen(false)
            }
          }}
        />
        {(query || value) && (
          <button
            type="button"
            className="autocomplete-clear"
            aria-label="Clear selection"
            onClick={() => {
              setDraftQuery('')
              onSelect(null)
              setOpen(true)
              inputRef.current?.focus()
            }}
          >
            ✕
          </button>
        )}
      </div>

      {open && (
        <div className="autocomplete-menu" role="listbox">
          {matches.length === 0 ? (
            <div className="autocomplete-empty">No matching products found</div>
          ) : (
            matches.map((item, idx) => {
              const price = getPrice?.(item)
              return (
                <button
                  key={item.id}
                  type="button"
                  role="option"
                  aria-selected={String(item.id) === value}
                  className={`autocomplete-option${idx === activeIndex ? ' active' : ''}`}
                  onMouseDown={(e) => {
                    e.preventDefault()
                    choose(item)
                  }}
                >
                  <div className="autocomplete-option-main">
                    <strong>{getTitle(item)}</strong>
                    <small>{getSubtext(item)}</small>
                  </div>
                  {price !== undefined && (
                    <span className="autocomplete-option-price">{currency.format(price)}</span>
                  )}
                </button>
              )
            })
          )}
        </div>
      )}
    </div>
  )
}

export function ProductBatchAutocomplete({
  batches,
  value,
  onSelect,
  placeholder = 'Search product by name, SKU, or batch…',
}: {
  batches: SellableBatchOption[]
  value: string
  onSelect: (batch: SellableBatchOption | null) => void
  placeholder?: string
}) {
  return (
    <EntityAutocomplete
      items={batches}
      value={value}
      onSelect={onSelect}
      getLabel={(b) => `${b.productItemName} (${b.batchNumber}, Rem: ${b.quantityRemaining})`}
      getTitle={(b) => b.productItemName}
      getSubtext={(b) => `${b.productItemSku} · Batch ${b.batchNumber} · Rem: ${b.quantityRemaining}`}
      getPrice={(b) => b.unitPrice}
      matchesFilter={(b, q) =>
        b.productItemName.toLowerCase().includes(q)
        || b.productItemSku.toLowerCase().includes(q)
        || b.batchNumber.toLowerCase().includes(q)
        || Boolean(b.productBarcode && b.productBarcode.toLowerCase().includes(q))
      }
      placeholder={placeholder}
      ariaLabel="Product"
    />
  )
}

export function ProductAutocomplete({
  products,
  value,
  onSelect,
  placeholder = 'Search product by name or SKU…',
}: {
  products: ProductOption[]
  value: string
  onSelect: (product: ProductOption | null) => void
  placeholder?: string
}) {
  return (
    <EntityAutocomplete
      items={products}
      value={value}
      onSelect={onSelect}
      getLabel={(p) => `${p.name} (${p.sku})`}
      getTitle={(p) => p.name}
      getSubtext={(p) => p.sku}
      matchesFilter={(p, q) =>
        p.name.toLowerCase().includes(q) || p.sku.toLowerCase().includes(q)
      }
      placeholder={placeholder}
      ariaLabel="Product"
    />
  )
}

export function SupplierAutocomplete({
  suppliers,
  value,
  onChange,
  placeholder = 'Search or enter new supplier…',
}: {
  suppliers: string[]
  value: string
  onChange: (value: string) => void
  placeholder?: string
}) {
  const [open, setOpen] = useState(false)
  const [activeIndex, setActiveIndex] = useState(0)
  const wrapRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    function handleOutside(e: MouseEvent) {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpen(false)
      }
    }
    document.addEventListener('mousedown', handleOutside)
    return () => document.removeEventListener('mousedown', handleOutside)
  }, [])

  const matches = useMemo(() => {
    const q = value.trim().toLowerCase()
    if (!q) return suppliers.slice(0, 10)
    return suppliers.filter((s) => s.toLowerCase().includes(q)).slice(0, 10)
  }, [suppliers, value])

  return (
    <div className="autocomplete-wrap" ref={wrapRef}>
      <div className="autocomplete-input-row">
        <input
          required
          type="text"
          role="combobox"
          aria-expanded={open}
          aria-autocomplete="list"
          aria-label="Supplier name"
          placeholder={placeholder}
          value={value}
          onFocus={() => {
            setOpen(true)
            setActiveIndex(0)
          }}
          onChange={(e) => {
            onChange(e.target.value)
            setOpen(true)
            setActiveIndex(0)
          }}
          onKeyDown={(e) => {
            if (!open) return
            if (e.key === 'ArrowDown') {
              e.preventDefault()
              setActiveIndex((i) => (matches.length ? (i + 1) % matches.length : 0))
            } else if (e.key === 'ArrowUp') {
              e.preventDefault()
              setActiveIndex((i) => (matches.length ? (i - 1 + matches.length) % matches.length : 0))
            } else if (e.key === 'Enter' && matches[activeIndex]) {
              e.preventDefault()
              onChange(matches[activeIndex])
              setOpen(false)
            } else if (e.key === 'Escape') {
              setOpen(false)
            }
          }}
        />
        {value && (
          <button
            type="button"
            className="autocomplete-clear"
            aria-label="Clear supplier"
            onClick={() => {
              onChange('')
              setOpen(true)
            }}
          >
            ✕
          </button>
        )}
      </div>

      {open && matches.length > 0 && (
        <div className="autocomplete-menu" role="listbox">
          {matches.map((s, idx) => (
            <button
              key={s}
              type="button"
              role="option"
              aria-selected={s.toLowerCase() === value.trim().toLowerCase()}
              className={`autocomplete-option${idx === activeIndex ? ' active' : ''}`}
              onMouseDown={(e) => {
                e.preventDefault()
                onChange(s)
                setOpen(false)
              }}
            >
              <div className="autocomplete-option-main">
                <strong>{s}</strong>
                <small>Existing supplier</small>
              </div>
            </button>
          ))}
        </div>
      )}
    </div>
  )
}
