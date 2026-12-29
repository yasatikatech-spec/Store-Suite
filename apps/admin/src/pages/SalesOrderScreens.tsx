import { useEffect, useState, type FormEvent } from 'react'
import { apiRequest, currency, formatDate } from '../api'
import { AdminModuleShell } from '../components/AdminModuleShell'
import type { ScreenProps } from '../types'

type SellableBatch = {
  id: number
  productItemId: number
  productItemSku: string
  productItemName: string
  batchNumber: string
  quantityRemaining: number
  unitPrice: number
}

type SaleItem = {
  id: number
  productBatchId: number
  batchNumber: string
  productItemName: string
  quantity: number
  unitPrice: number
  discount: number
  lineTotal: number
  returnedQuantity: number
}

type Sale = {
  id: number
  invoiceNumber: string
  customerName: string
  saleDate: string
  totalAmount: number
  deliveryCharge: number
  roundOffAmount: number
  grandTotal: number
  paymentStatus: string
  paymentMethod: string
  balanceAmount: number | null
  items: SaleItem[]
}

type PagedSales = {
  items: Sale[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

type OnlineOrderItem = {
  id: number
  productItemId: number
  productName: string
  quantity: number
  unitPrice: number
  lineTotal: number
}

type OnlineOrder = {
  id: number
  orderNumber: string
  customerName: string
  customerPhone: string
  customerEmail: string | null
  shippingAddress: string
  status: string
  totalAmount: number
  discountAmount: number
  grandTotal: number
  createdAt: string
  items: OnlineOrderItem[]
}

type SaleEstimation = {
  id: number
  estimateNumber: string
  customerName: string
  estimateDate: string
  totalAmount: number
  deliveryCharge: number
  roundOffAmount: number
  grandTotal: number
  status: string
  convertedSaleId: number | null
  convertedSaleInvoiceNumber: string | null
  items: { productBatchId: number; productItemName: string; batchNumber: string; quantity: number; unitPrice: number; discount: number; lineTotal: number }[]
}

type PagedEstimations = {
  items: SaleEstimation[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export function SalesScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [data, setData] = useState<PagedSales | null>(null)
  const [batches, setBatches] = useState<SellableBatch[]>([])
  const [search, setSearch] = useState('')
  const [searchInput, setSearchInput] = useState('')
  const [page, setPage] = useState(1)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  const [showCreate, setShowCreate] = useState(false)
  const [customerName, setCustomerName] = useState('Walk-in Customer')
  const [paymentStatus, setPaymentStatus] = useState('Received')
  const [paymentMethod, setPaymentMethod] = useState('Cash')
  const [deliveryCharge, setDeliveryCharge] = useState('0')
  const [roundOffAmount, setRoundOffAmount] = useState('0')
  const [lines, setLines] = useState<{ productBatchId: number; quantity: number; unitPrice: number; discount: number }[]>([])
  const [saving, setSaving] = useState(false)
  const [selectedSale, setSelectedSale] = useState<Sale | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    const query = new URLSearchParams({ page: String(page), pageSize: '25' })
    if (search) query.set('search', search)
    apiRequest<PagedSales>(`/api/admin/sales?${query}`, { signal: controller.signal })
      .then(setData)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load sales.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [page, search, refreshKey])

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ batches: SellableBatch[] }>('/api/admin/sales/lookups', { signal: controller.signal })
      .then((res) => setBatches(res.batches))
      .catch(() => {})
    return () => controller.abort()
  }, [refreshKey])

  function openNewSale() {
    const first = batches[0]
    setCustomerName('Walk-in Customer')
    setPaymentStatus('Received'); setPaymentMethod('Cash')
    setDeliveryCharge('0'); setRoundOffAmount('0')
    setLines(first ? [{ productBatchId: first.id, quantity: 1, unitPrice: first.unitPrice, discount: 0 }] : [])
    setShowCreate(true); setError(null); setNotice(null)
  }

  async function createSale(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest<Sale>('/api/admin/sales', {
        method: 'POST',
        body: JSON.stringify({
          customerName,
          saleDate: new Date().toISOString(),
          deliveryCharge: Number(deliveryCharge) || 0,
          roundOffAmount: Number(roundOffAmount) || 0,
          paymentStatus,
          paymentMethod,
          items: lines,
        }),
      }, csrfToken)
      setNotice('Sale recorded.'); setShowCreate(false); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create sale.')
    } finally { setSaving(false) }
  }

  async function markPaid(sale: Sale) {
    if (!csrfToken) return
    try {
      await apiRequest(`/api/admin/sales/${sale.id}/payment`, {
        method: 'PUT',
        body: JSON.stringify({ paymentStatus: 'Received', followUpDate: null, balanceAmount: 0, paymentMethod: sale.paymentMethod }),
      }, csrfToken)
      setNotice(`Marked ${sale.invoiceNumber} as Paid.`)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update payment.')
    }
  }

  async function deleteSale(sale: Sale) {
    if (!csrfToken || !window.confirm(`Delete invoice ${sale.invoiceNumber}? Stock will be restored.`)) return
    try {
      await apiRequest<void>(`/api/admin/sales/${sale.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Sale deleted.'); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete sale.')
    }
  }

  const linesTotal = lines.reduce((sum, l) => sum + (l.quantity * l.unitPrice - l.discount), 0)
  const grandTotal = linesTotal + (Number(deliveryCharge) || 0) + (Number(roundOffAmount) || 0)

  return (
    <AdminModuleShell
      activeModule="Sales"
      title="Sales & POS"
      eyebrow="REVENUE"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={<button className="primary-button" type="button" style={{ padding: '0 16px' }} onClick={openNewSale}>+ Record sale</button>}
    >
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <section className="panel admin-panel">
        <div className="admin-toolbar">
          <form className="admin-filters" onSubmit={(e) => { e.preventDefault(); setPage(1); setSearch(searchInput.trim()); setLoading(true) }}>
            <input placeholder="Search invoice or customer…" value={searchInput} onChange={(e) => setSearchInput(e.target.value)} />
            <button className="secondary-button" type="submit">Search</button>
          </form>
          <span className="date-label">{data?.totalCount ?? 0} sales</span>
        </div>
        {loading ? <p className="empty-state">Loading sales…</p> : !data?.items.length ? <p className="empty-state">No sales recorded.</p> : (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Invoice</th><th>Date</th><th>Customer</th><th>Grand Total</th><th>Payment</th><th /></tr></thead>
                <tbody>
                  {data.items.map((s) => (
                    <tr key={s.id}>
                      <td><strong>{s.invoiceNumber}</strong><small>{s.items.length} item(s)</small></td>
                      <td>{formatDate(s.saleDate)}</td>
                      <td>{s.customerName}</td>
                      <td><strong>{currency.format(s.grandTotal)}</strong></td>
                      <td>
                        <span className={`badge ${s.paymentStatus === 'Received' ? 'success' : 'warn'}`}>{s.paymentStatus}</span>{' '}
                        <small>{s.paymentMethod}</small>
                      </td>
                      <td className="row-actions">
                        <button className="text-button" type="button" onClick={() => setSelectedSale(s)}>View</button>
                        {s.paymentStatus !== 'Received' && <button className="text-button" type="button" onClick={() => void markPaid(s)}>Mark Received</button>}
                        <button className="text-button danger-text" type="button" onClick={() => void deleteSale(s)}>Delete</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {data.totalPages > 1 && (
              <nav className="category-pagination">
                <button className="secondary-button" type="button" disabled={page <= 1} onClick={() => { setPage((p) => p - 1); setLoading(true) }}>Previous</button>
                <span>Page {page} of {data.totalPages}</span>
                <button className="secondary-button" type="button" disabled={page >= data.totalPages} onClick={() => { setPage((p) => p + 1); setLoading(true) }}>Next</button>
              </nav>
            )}
          </>
        )}
      </section>

      {showCreate && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <form className="modal-card admin-form" onSubmit={(e) => void createSale(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">NEW SALE</span><h2>Record POS sale</h2></div>
              <button className="text-button" type="button" onClick={() => setShowCreate(false)}>Close ✕</button>
            </div>
            <div className="admin-form-grid">
              <label>Customer name<input required value={customerName} onChange={(e) => setCustomerName(e.target.value)} /></label>
              <label>Payment method<select value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)}><option value="Cash">Cash</option><option value="Upi">UPI</option><option value="BankTransfer">Bank transfer</option><option value="Cheque">Cheque</option><option value="Other">Other</option></select></label>
              <label>Payment status<select value={paymentStatus} onChange={(e) => setPaymentStatus(e.target.value)}><option value="Received">Received</option><option value="Partial">Partial</option><option value="Credit">Credit</option></select></label>
              <label>Delivery charge (₹)<input type="number" step="0.01" value={deliveryCharge} onChange={(e) => setDeliveryCharge(e.target.value)} /></label>
            </div>
            <div className="attribute-editor-heading">
              <strong>Line items</strong>
              <button className="text-button" type="button" onClick={() => { const b = batches[0]; if (b) setLines((c) => [...c, { productBatchId: b.id, quantity: 1, unitPrice: b.unitPrice, discount: 0 }]) }}>+ Add item</button>
            </div>
            {lines.map((line, idx) => (
              <div key={idx} className="line-item-row" style={{ gridTemplateColumns: '2fr 70px 90px 80px auto' }}>
                <select value={line.productBatchId} onChange={(e) => {
                  const id = Number(e.target.value)
                  const b = batches.find((x) => x.id === id)
                  setLines((c) => c.map((x, i) => i === idx ? { ...x, productBatchId: id, unitPrice: b?.unitPrice ?? x.unitPrice } : x))
                }}>
                  {batches.map((b) => <option key={b.id} value={b.id}>{b.productItemName} ({b.batchNumber}, Rem: {b.quantityRemaining})</option>)}
                </select>
                <input type="number" min="1" value={line.quantity} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, quantity: Number(e.target.value) } : x))} />
                <input type="number" step="0.01" value={line.unitPrice} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, unitPrice: Number(e.target.value) } : x))} />
                <input type="number" step="0.01" placeholder="Disc" value={line.discount} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, discount: Number(e.target.value) } : x))} />
                <button className="text-button danger-text" type="button" onClick={() => setLines((c) => c.filter((_, i) => i !== idx))}>✕</button>
              </div>
            ))}
            <div style={{ textAlign: 'right', fontWeight: 600, fontSize: '0.875rem', color: '#26364b' }}>
              Grand Total: {currency.format(grandTotal)}
            </div>
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={saving || lines.length === 0}>{saving ? 'Saving…' : 'Complete sale'}</button>
              <button className="secondary-button" type="button" onClick={() => setShowCreate(false)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {selectedSale && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <div className="modal-card admin-stack">
            <div className="panel-heading">
              <div><span className="eyebrow">INVOICE</span><h2>{selectedSale.invoiceNumber} — {selectedSale.customerName}</h2></div>
              <button className="text-button" type="button" onClick={() => setSelectedSale(null)}>Close ✕</button>
            </div>
            <table className="admin-table">
              <thead><tr><th>Product</th><th>Batch</th><th>Qty</th><th>Unit Price</th><th>Discount</th><th>Total</th></tr></thead>
              <tbody>
                {selectedSale.items.map((it) => (
                  <tr key={it.id}>
                    <td>{it.productItemName}</td>
                    <td>{it.batchNumber}</td>
                    <td>{it.quantity}{it.returnedQuantity > 0 ? ` (-${it.returnedQuantity} ret)` : ''}</td>
                    <td>{currency.format(it.unitPrice)}</td>
                    <td>{currency.format(it.discount)}</td>
                    <td><strong>{currency.format(it.lineTotal)}</strong></td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span>Delivery: {currency.format(selectedSale.deliveryCharge)} · Grand Total: <strong>{currency.format(selectedSale.grandTotal)}</strong></span>
              <button className="secondary-button" type="button" onClick={() => window.print()}>Print invoice</button>
            </div>
          </div>
        </div>
      )}
    </AdminModuleShell>
  )
}

export function OnlineOrdersScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [orders, setOrders] = useState<OnlineOrder[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<OnlineOrder[]>('/api/admin/online-orders', { signal: controller.signal })
      .then(setOrders)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load online orders.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  async function updateStatus(order: OnlineOrder, status: string) {
    if (!csrfToken) return
    setError(null); setNotice(null)
    try {
      await apiRequest(`/api/admin/online-orders/${order.id}/status`, {
        method: 'PUT',
        body: JSON.stringify({ status }),
      }, csrfToken)
      setNotice(`Order ${order.orderNumber} updated to ${status}.`)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update status.')
    }
  }

  return (
    <AdminModuleShell activeModule="OnlineOrders" title="Online orders" eyebrow="STOREFRONT FULFILLMENT" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <section className="panel admin-panel">
        <div className="admin-toolbar"><h2>{orders.length} online orders</h2></div>
        {loading ? <p className="empty-state">Loading orders…</p> : orders.length === 0 ? <p className="empty-state">No online orders yet.</p> : (
          <div className="admin-table-wrap">
            <table className="admin-table">
              <thead><tr><th>Order</th><th>Date</th><th>Customer</th><th>Items</th><th>Total</th><th>Status</th></tr></thead>
              <tbody>
                {orders.map((o) => (
                  <tr key={o.id}>
                    <td><strong>{o.orderNumber}</strong></td>
                    <td>{formatDate(o.createdAt)}</td>
                    <td><strong>{o.customerName}</strong><small>{o.customerPhone} · {o.shippingAddress}</small></td>
                    <td>{o.items.map((i) => `${i.productName} ×${i.quantity}`).join(', ')}</td>
                    <td><strong>{currency.format(o.grandTotal)}</strong></td>
                    <td>
                      <select value={o.status} onChange={(e) => void updateStatus(o, e.target.value)}>
                        <option value="New">New</option>
                        <option value="Confirmed">Confirmed</option>
                        <option value="Cancelled">Cancelled</option>
                      </select>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </AdminModuleShell>
  )
}

export function SaleEstimationsScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [data, setData] = useState<PagedEstimations | null>(null)
  const [batches, setBatches] = useState<SellableBatch[]>([])
  const [page, setPage] = useState(1)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  const [showCreate, setShowCreate] = useState(false)
  const [customerName, setCustomerName] = useState('')
  const [deliveryCharge, setDeliveryCharge] = useState('0')
  const [lines, setLines] = useState<{ productBatchId: number; quantity: number; unitPrice: number; discount: number }[]>([])
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<PagedEstimations>(`/api/admin/sale-estimations?page=${page}&pageSize=25`, { signal: controller.signal })
      .then(setData)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load estimations.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [page, refreshKey])

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ batches: SellableBatch[] }>('/api/admin/sale-estimations/lookups', { signal: controller.signal })
      .then((res) => setBatches(res.batches))
      .catch(() => {})
    return () => controller.abort()
  }, [])

  function openNew() {
    const first = batches[0]
    setCustomerName(''); setDeliveryCharge('0')
    setLines(first ? [{ productBatchId: first.id, quantity: 1, unitPrice: first.unitPrice, discount: 0 }] : [])
    setShowCreate(true); setError(null); setNotice(null)
  }

  async function createEstimation(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest('/api/admin/sale-estimations', {
        method: 'POST',
        body: JSON.stringify({
          customerName,
          estimateDate: new Date().toISOString(),
          deliveryCharge: Number(deliveryCharge) || 0,
          roundOffAmount: 0,
          items: lines,
        }),
      }, csrfToken)
      setNotice('Estimation created.'); setShowCreate(false); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create estimation.')
    } finally { setSaving(false) }
  }

  async function convertToSale(est: SaleEstimation) {
    if (!csrfToken || !window.confirm(`Convert ${est.estimateNumber} to a real sale?`)) return
    try {
      const sale = await apiRequest<Sale>(`/api/admin/sale-estimations/${est.id}/convert`, { method: 'POST', body: '{}' }, csrfToken)
      setNotice(`Converted to invoice ${sale.invoiceNumber}.`)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Conversion failed.')
    }
  }

  async function deleteEst(est: SaleEstimation) {
    if (!csrfToken || !window.confirm(`Delete estimation ${est.estimateNumber}?`)) return
    try {
      await apiRequest<void>(`/api/admin/sale-estimations/${est.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Estimation deleted.'); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed.')
    }
  }

  return (
    <AdminModuleShell
      activeModule="SaleEstimations"
      title="Sale estimations"
      eyebrow="QUOTATIONS"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={<button className="primary-button" type="button" style={{ padding: '0 16px' }} onClick={openNew}>+ New estimation</button>}
    >
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <section className="panel admin-panel">
        <div className="admin-toolbar"><h2>{data?.totalCount ?? 0} estimations</h2></div>
        {loading ? <p className="empty-state">Loading estimations…</p> : !data?.items.length ? <p className="empty-state">No estimations yet.</p> : (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Estimate #</th><th>Date</th><th>Customer</th><th>Grand Total</th><th>Status</th><th /></tr></thead>
                <tbody>
                  {data.items.map((est) => (
                    <tr key={est.id}>
                      <td><strong>{est.estimateNumber}</strong></td>
                      <td>{formatDate(est.estimateDate)}</td>
                      <td>{est.customerName}</td>
                      <td><strong>{currency.format(est.grandTotal)}</strong></td>
                      <td>
                        <span className={`badge ${est.status === 'Converted' ? 'success' : 'info'}`}>{est.status}</span>
                        {est.convertedSaleInvoiceNumber && <small>→ {est.convertedSaleInvoiceNumber}</small>}
                      </td>
                      <td className="row-actions">
                        {est.status !== 'Converted' && <button className="text-button" type="button" onClick={() => void convertToSale(est)}>Convert to Sale</button>}
                        <button className="text-button danger-text" type="button" onClick={() => void deleteEst(est)}>Delete</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {data.totalPages > 1 && (
              <nav className="category-pagination">
                <button className="secondary-button" type="button" disabled={page <= 1} onClick={() => { setPage((p) => p - 1); setLoading(true) }}>Previous</button>
                <span>Page {page} of {data.totalPages}</span>
                <button className="secondary-button" type="button" disabled={page >= data.totalPages} onClick={() => { setPage((p) => p + 1); setLoading(true) }}>Next</button>
              </nav>
            )}
          </>
        )}
      </section>

      {showCreate && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <form className="modal-card admin-form" onSubmit={(e) => void createEstimation(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">NEW QUOTATION</span><h2>Create estimation</h2></div>
              <button className="text-button" type="button" onClick={() => setShowCreate(false)}>Close ✕</button>
            </div>
            <div className="admin-form-grid">
              <label>Customer name<input required value={customerName} onChange={(e) => setCustomerName(e.target.value)} /></label>
              <label>Delivery charge (₹)<input type="number" step="0.01" value={deliveryCharge} onChange={(e) => setDeliveryCharge(e.target.value)} /></label>
            </div>
            <div className="attribute-editor-heading">
              <strong>Items</strong>
              <button className="text-button" type="button" onClick={() => { const b = batches[0]; if (b) setLines((c) => [...c, { productBatchId: b.id, quantity: 1, unitPrice: b.unitPrice, discount: 0 }]) }}>+ Add item</button>
            </div>
            {lines.map((line, idx) => (
              <div key={idx} className="line-item-row" style={{ gridTemplateColumns: '2fr 70px 90px 80px auto' }}>
                <select value={line.productBatchId} onChange={(e) => {
                  const id = Number(e.target.value)
                  const b = batches.find((x) => x.id === id)
                  setLines((c) => c.map((x, i) => i === idx ? { ...x, productBatchId: id, unitPrice: b?.unitPrice ?? x.unitPrice } : x))
                }}>
                  {batches.map((b) => <option key={b.id} value={b.id}>{b.productItemName} ({b.batchNumber})</option>)}
                </select>
                <input type="number" min="1" value={line.quantity} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, quantity: Number(e.target.value) } : x))} />
                <input type="number" step="0.01" value={line.unitPrice} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, unitPrice: Number(e.target.value) } : x))} />
                <input type="number" step="0.01" value={line.discount} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, discount: Number(e.target.value) } : x))} />
                <button className="text-button danger-text" type="button" onClick={() => setLines((c) => c.filter((_, i) => i !== idx))}>✕</button>
              </div>
            ))}
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={saving || lines.length === 0}>{saving ? 'Saving…' : 'Create estimation'}</button>
              <button className="secondary-button" type="button" onClick={() => setShowCreate(false)}>Cancel</button>
            </div>
          </form>
        </div>
      )}
    </AdminModuleShell>
  )
}
