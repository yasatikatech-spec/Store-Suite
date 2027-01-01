import { useEffect, useMemo, useState } from 'react'
import QRCode from 'qrcode'
import { apiRequest, currency } from '../api'
import { AdminModuleShell } from '../components/AdminModuleShell'
import type { ScreenProps } from '../types'

type QrProductItem = {
  id: number
  sku: string
  barcode: string | null
  name: string
  categoryId: number
  categoryName: string
  quantityInStock: number
  storefrontPrice: number | null
  isActive: boolean
}

type CategoryOption = {
  id: number
  name: string
  isActive: boolean
}

type PageSizeOption = 'a4' | 'letter' | 'thermal-50x30' | 'thermal-38x25' | 'thermal-100x50'

const PAGE_SIZE_META: Record<PageSizeOption, { label: string; width: string; defaultCols: number; isThermal: boolean }> = {
  a4: { label: 'A4 (210 × 297 mm)', width: '210mm', defaultCols: 4, isThermal: false },
  letter: { label: 'Letter (8.5 × 11 in)', width: '215.9mm', defaultCols: 4, isThermal: false },
  'thermal-50x30': { label: 'Thermal Roll (50 × 30 mm)', width: '50mm', defaultCols: 1, isThermal: true },
  'thermal-38x25': { label: 'Thermal Roll (38 × 25 mm)', width: '38mm', defaultCols: 1, isThermal: true },
  'thermal-100x50': { label: 'Thermal Roll (100 × 50 mm)', width: '100mm', defaultCols: 2, isThermal: true },
}

export function BulkQrPrintScreen({ session, onSignOut, onNavigate }: ScreenProps) {
  const [products, setProducts] = useState<QrProductItem[]>([])
  const [categories, setCategories] = useState<CategoryOption[]>([])
  const [categoryId, setCategoryId] = useState('')
  const [search, setSearch] = useState('')
  const [copiesById, setCopiesById] = useState<Record<number, number>>({})
  const [qrUrls, setQrUrls] = useState<Record<number, string>>({})

  const [pageSize, setPageSize] = useState<PageSizeOption>('a4')
  const [columns, setColumns] = useState(4)
  const [qrPx, setQrPx] = useState(110)
  const [showName, setShowName] = useState(true)
  const [showSku, setShowSku] = useState(true)
  const [showPrice, setShowPrice] = useState(true)
  const [showStoreName, setShowStoreName] = useState(false)

  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    Promise.all([
      apiRequest<{ items: QrProductItem[] }>('/api/admin/products?page=1&pageSize=200', { signal: controller.signal }),
      apiRequest<{ categories: CategoryOption[] }>('/api/admin/products/lookups', { signal: controller.signal }),
    ])
      .then(([prodRes, lookupRes]) => {
        setProducts((prodRes.items ?? []).filter((p) => p.isActive))
        setCategories((lookupRes.categories ?? []).filter((c) => c.isActive))
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load products for QR printing.')
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })
    return () => controller.abort()
  }, [])

  const filteredProducts = useMemo(() => {
    const q = search.trim().toLowerCase()
    return products.filter((p) => {
      if (categoryId && p.categoryId !== Number(categoryId)) return false
      if (!q) return true
      return (
        p.name.toLowerCase().includes(q) ||
        p.sku.toLowerCase().includes(q) ||
        (p.barcode ?? '').toLowerCase().includes(q)
      )
    })
  }, [products, categoryId, search])

  const selectedEntries = useMemo(
    () =>
      products
        .map((p) => ({ product: p, copies: copiesById[p.id] ?? 0 }))
        .filter((e) => e.copies > 0),
    [products, copiesById],
  )

  const totalLabels = useMemo(
    () => selectedEntries.reduce((sum, e) => sum + e.copies, 0),
    [selectedEntries],
  )

  useEffect(() => {
    let cancelled = false
    const missing = selectedEntries
      .map((e) => e.product)
      .filter((p) => !qrUrls[p.id])
    if (missing.length === 0) return

    Promise.all(
      missing.map(async (p) => {
        const code = (p.barcode || p.sku).trim()
        const url = await QRCode.toDataURL(code, { width: 280, margin: 1, errorCorrectionLevel: 'M' })
        return [p.id, url] as const
      }),
    )
      .then((pairs) => {
        if (cancelled) return
        setQrUrls((prev) => {
          const next = { ...prev }
          for (const [id, url] of pairs) next[id] = url
          return next
        })
      })
      .catch(() => {})

    return () => {
      cancelled = true
    }
  }, [selectedEntries, qrUrls])

  function toggleProduct(id: number) {
    setCopiesById((prev) => ({
      ...prev,
      [id]: (prev[id] ?? 0) > 0 ? 0 : 1,
    }))
  }

  function selectAllFiltered() {
    setCopiesById((prev) => {
      const next = { ...prev }
      for (const p of filteredProducts) {
        if ((next[p.id] ?? 0) === 0) next[p.id] = 1
      }
      return next
    })
  }

  function setFilteredCopiesToStock() {
    setCopiesById((prev) => {
      const next = { ...prev }
      for (const p of filteredProducts) {
        next[p.id] = Math.max(1, p.quantityInStock)
      }
      return next
    })
  }

  function clearSelection() {
    setCopiesById({})
  }

  const pageMeta = PAGE_SIZE_META[pageSize]

  return (
    <AdminModuleShell
      activeModule="QrLabels"
      title="Bulk QR print"
      eyebrow="CATALOG & LABELS"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={
        <button
          className="primary-button"
          type="button"
          style={{ padding: '0 16px' }}
          disabled={totalLabels === 0}
          onClick={() => window.print()}
        >
          Print {totalLabels > 0 ? `${totalLabels} label${totalLabels === 1 ? '' : 's'}` : 'labels'}
        </button>
      }
    >
      {error && <p className="notice error-notice" role="alert">{error}</p>}

      <div className="admin-two-col qr-print-controls">
        <section className="panel admin-panel">
          <div className="admin-toolbar">
            <div>
              <span className="eyebrow">SELECT PRODUCTS</span>
              <h2>{filteredProducts.length} products</h2>
            </div>
            <div className="row-actions">
              <button className="secondary-button" type="button" onClick={selectAllFiltered}>Select all</button>
              <button className="secondary-button" type="button" onClick={setFilteredCopiesToStock}>Qty = stock</button>
              <button className="secondary-button" type="button" onClick={clearSelection}>Clear</button>
            </div>
          </div>

          <div className="admin-filters" style={{ marginBottom: '12px' }}>
            <input
              placeholder="Search name, SKU, or barcode…"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
            <select value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
              <option value="">All categories</option>
              {categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </div>

          {loading ? (
            <p className="empty-state">Loading products…</p>
          ) : filteredProducts.length === 0 ? (
            <p className="empty-state">No active products match your filter.</p>
          ) : (
            <div className="admin-table-wrap" style={{ maxHeight: '420px', overflowY: 'auto' }}>
              <table className="admin-table">
                <thead>
                  <tr>
                    <th style={{ width: '32px' }} />
                    <th>Product</th>
                    <th>Category</th>
                    <th>Stock</th>
                    <th style={{ width: '92px' }}>Copies</th>
                  </tr>
                </thead>
                <tbody>
                  {filteredProducts.map((p) => {
                    const copies = copiesById[p.id] ?? 0
                    return (
                      <tr key={p.id}>
                        <td>
                          <input
                            type="checkbox"
                            aria-label={`Select ${p.name}`}
                            checked={copies > 0}
                            onChange={() => toggleProduct(p.id)}
                          />
                        </td>
                        <td>
                          <strong>{p.name}</strong>
                          <small>{p.sku}{p.barcode && p.barcode !== p.sku ? ` · ${p.barcode}` : ''}</small>
                        </td>
                        <td>{p.categoryName}</td>
                        <td>{p.quantityInStock}</td>
                        <td>
                          <input
                            type="number"
                            min={0}
                            max={500}
                            aria-label={`Copies for ${p.name}`}
                            value={copies}
                            onChange={(e) => {
                              const val = Math.max(0, Math.min(500, Number(e.target.value) || 0))
                              setCopiesById((prev) => ({ ...prev, [p.id]: val }))
                            }}
                            style={{ width: '76px', height: '34px', padding: '4px 8px', border: '1px solid #dfe4ea', borderRadius: '4px' }}
                          />
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          )}
        </section>

        <section className="panel admin-panel admin-form">
          <div className="panel-heading">
            <div>
              <span className="eyebrow">LABEL SETTINGS</span>
              <h2>Page &amp; QR layout</h2>
            </div>
          </div>
          <label>Page size
            <select
              value={pageSize}
              onChange={(e) => {
                const next = e.target.value as PageSizeOption
                setPageSize(next)
                setColumns(PAGE_SIZE_META[next].defaultCols)
              }}
            >
              {Object.entries(PAGE_SIZE_META).map(([key, meta]) => (
                <option key={key} value={key}>{meta.label}</option>
              ))}
            </select>
          </label>
          <div className="admin-form-grid">
            <label>Labels per row
              <select value={columns} onChange={(e) => setColumns(Number(e.target.value))}>
                <option value={1}>1 per row</option>
                <option value={2}>2 per row</option>
                <option value={3}>3 per row</option>
                <option value={4}>4 per row</option>
                <option value={5}>5 per row</option>
              </select>
            </label>
            <label>QR code size
              <select value={qrPx} onChange={(e) => setQrPx(Number(e.target.value))}>
                <option value={72}>Small (72 px)</option>
                <option value={110}>Medium (110 px)</option>
                <option value={144}>Large (144 px)</option>
                <option value={180}>Extra large (180 px)</option>
              </select>
            </label>
          </div>
          <div className="admin-form-grid">
            <label className="admin-check-label"><input type="checkbox" checked={showName} onChange={(e) => setShowName(e.target.checked)} /> Show product name</label>
            <label className="admin-check-label"><input type="checkbox" checked={showSku} onChange={(e) => setShowSku(e.target.checked)} /> Show SKU / code</label>
            <label className="admin-check-label"><input type="checkbox" checked={showPrice} onChange={(e) => setShowPrice(e.target.checked)} /> Show price</label>
            <label className="admin-check-label"><input type="checkbox" checked={showStoreName} onChange={(e) => setShowStoreName(e.target.checked)} /> Show store name</label>
          </div>
          <div className="po-total-bar">
            <span>Selected: <strong>{selectedEntries.length}</strong> product(s)</span>
            <strong>{totalLabels} label(s)</strong>
          </div>
          <button
            className="primary-button"
            type="button"
            disabled={totalLabels === 0}
            onClick={() => window.print()}
          >
            Print / Save PDF
          </button>
        </section>
      </div>

      <section className="panel admin-panel" style={{ marginTop: '16px' }}>
        <div className="panel-heading qr-print-controls" style={{ marginBottom: '12px' }}>
          <div>
            <span className="eyebrow">PRINT PREVIEW</span>
            <h2>{pageMeta.label} · {totalLabels} label{totalLabels === 1 ? '' : 's'}</h2>
          </div>
        </div>
        {totalLabels === 0 ? (
          <p className="empty-state">Select one or more products above to preview QR labels.</p>
        ) : (
          <div
            className="qr-print-sheet"
            style={{
              maxWidth: pageMeta.isThermal ? pageMeta.width : '100%',
              gridTemplateColumns: `repeat(${columns}, minmax(0, 1fr))`,
            }}
          >
            {selectedEntries.flatMap(({ product, copies }) =>
              Array.from({ length: copies }, (_, idx) => (
                <div className="qr-label-card" key={`${product.id}-${idx}`}>
                  {showStoreName && session.storeName && (
                    <div className="qr-label-store">{session.storeName}</div>
                  )}
                  {qrUrls[product.id] ? (
                    <img
                      src={qrUrls[product.id]}
                      alt={product.name}
                      style={{ width: `${qrPx}px`, height: `${qrPx}px` }}
                    />
                  ) : (
                    <div style={{ width: `${qrPx}px`, height: `${qrPx}px` }} />
                  )}
                  {showName && <div className="qr-label-name">{product.name}</div>}
                  {showSku && <div className="qr-label-sku">{product.barcode || product.sku}</div>}
                  {showPrice && product.storefrontPrice != null && (
                    <div className="qr-label-price">{currency.format(product.storefrontPrice)}</div>
                  )}
                </div>
              )),
            )}
          </div>
        )}
      </section>
    </AdminModuleShell>
  )
}
