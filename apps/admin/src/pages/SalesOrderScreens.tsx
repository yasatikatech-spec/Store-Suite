import { useEffect, useState, type FormEvent } from 'react'
import { apiRequest, currency, formatDate } from '../api'
import { AdminModuleShell } from '../components/AdminModuleShell'
import { ProductBatchAutocomplete } from '../components/ProductBatchAutocomplete'
import { QrScannerModal, type QrScanResult } from '../components/QrScannerModal'
import type { ScreenProps } from '../types'

type SellableBatch = {
  id: number
  productItemId: number
  productItemSku: string
  productBarcode: string | null
  productItemName: string
  batchNumber: string
  quantityRemaining: number
  unitPrice: number
  gstRate: number
  tracksSerial?: boolean
  availableSerials?: string[]
}

type SaleItem = {
  id: number
  productBatchId: number
  batchNumber: string
  productItemName: string
  quantity: number
  unitPrice: number
  discount: number
  gstRate: number
  taxAmount: number
  lineTotal: number
  returnedQuantity: number
}

type Sale = {
  id: number
  invoiceNumber: string
  customerName: string
  saleDate: string
  totalAmount: number
  totalTaxAmount: number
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
  const [editingSaleId, setEditingSaleId] = useState<number | null>(null)
  const [editingSaleInvoice, setEditingSaleInvoice] = useState('')
  const [editingSaleDate, setEditingSaleDate] = useState('')
  const [customerName, setCustomerName] = useState('Walk-in Customer')
  const [paymentStatus, setPaymentStatus] = useState('Received')
  const [paymentMethod, setPaymentMethod] = useState('Cash')
  const [deliveryCharge, setDeliveryCharge] = useState('0')
  const [roundOffAmount, setRoundOffAmount] = useState('0')
  const gstEnabled = Boolean(session.gstEnabled || session.modules.includes('Gst'))
  const [lines, setLines] = useState<{ productBatchId: string; quantity: string; unitPrice: string; discount: string; gstRate: string; serialNumbers?: string }[]>([])
  const [scanCode, setScanCode] = useState('')
  const [showQrScanner, setShowQrScanner] = useState(false)
  const [saving, setSaving] = useState(false)
  const [selectedSale, setSelectedSale] = useState<Sale | null>(null)
  const [returningSale, setReturningSale] = useState<Sale | null>(null)
  const [returnQtys, setReturnQtys] = useState<Record<number, number>>({})
  const [returnRefund, setReturnRefund] = useState('0')
  const [returnMethod, setReturnMethod] = useState('Cash')
  const [returnReason, setReturnReason] = useState('')
  const [returning, setReturning] = useState(false)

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
    setEditingSaleId(null)
    setEditingSaleInvoice('')
    setEditingSaleDate('')
    setCustomerName('Walk-in Customer')
    setPaymentStatus('Received'); setPaymentMethod('Cash')
    setDeliveryCharge('0'); setRoundOffAmount('0')
    setLines([{ productBatchId: '', quantity: '', unitPrice: '', discount: '', gstRate: '0' }])
    setShowCreate(true); setError(null); setNotice(null)
  }

  function openEditSale(s: Sale) {
    setEditingSaleId(s.id)
    setEditingSaleInvoice(s.invoiceNumber)
    setEditingSaleDate(s.saleDate)
    setCustomerName(s.customerName)
    setPaymentStatus(s.paymentStatus)
    setPaymentMethod(s.paymentMethod)
    setDeliveryCharge(String(s.deliveryCharge ?? 0))
    setRoundOffAmount(String(s.roundOffAmount ?? 0))
    setLines(s.items.map((it) => ({
      productBatchId: String(it.productBatchId),
      quantity: String(it.quantity),
      unitPrice: String(it.unitPrice),
      discount: String(it.discount ?? 0),
      gstRate: String(it.gstRate ?? 0),
    })))
    setShowCreate(true); setError(null); setNotice(null)
  }

  async function createSale(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    const parsedItems = lines
      .filter((l) => l.productBatchId && Number(l.quantity) > 0)
      .map((l) => {
        const serials = (l.serialNumbers ?? '')
          .split(/[\n,]+/)
          .map((s) => s.trim())
          .filter(Boolean)
        return {
          productBatchId: Number(l.productBatchId),
          quantity: Number(l.quantity),
          unitPrice: Number(l.unitPrice) || 0,
          discount: Number(l.discount) || 0,
          gstRate: gstEnabled ? (Number(l.gstRate) || 0) : 0,
          serialNumbers: serials.length > 0 ? serials : null,
        }
      })
    if (parsedItems.length === 0 || parsedItems.length !== lines.length) {
      setError('Select a product and enter a valid quantity for every line item.')
      return
    }
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest<Sale>(
        editingSaleId === null ? '/api/admin/sales' : `/api/admin/sales/${editingSaleId}`,
        {
          method: editingSaleId === null ? 'POST' : 'PUT',
          body: JSON.stringify({
            id: editingSaleId ?? 0,
            invoiceNumber: editingSaleId === null ? undefined : editingSaleInvoice,
            customerName,
            saleDate: editingSaleId === null ? new Date().toISOString() : editingSaleDate,
            deliveryCharge: Number(deliveryCharge) || 0,
            roundOffAmount: Number(roundOffAmount) || 0,
            paymentStatus,
            paymentMethod,
            items: parsedItems,
          }),
        },
        csrfToken,
      )
      setNotice(editingSaleId === null ? 'Sale recorded.' : `Updated ${editingSaleInvoice}.`)
      setShowCreate(false); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save sale.')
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

  function applyScannedCode(rawCode: string): QrScanResult {
    const code = rawCode.trim().toLowerCase()
    if (!code) return { ok: false, message: 'Empty QR code.' }
    const match = batches.find(
      (b) => (b.productBarcode && b.productBarcode.toLowerCase() === code)
        || b.productItemSku.toLowerCase() === code
        || b.batchNumber.toLowerCase() === code,
    )
    if (!match) {
      const msg = `No sellable batch found for QR/SKU "${rawCode.trim()}".`
      setError(msg)
      return { ok: false, message: msg }
    }
    setError(null)
    const matchId = String(match.id)
    const existing = lines.find((l) => l.productBatchId === matchId)
    const nextQty = existing ? (Number(existing.quantity) || 0) + 1 : 1
    setLines((curr) => {
      const existingIdx = curr.findIndex((l) => l.productBatchId === matchId)
      if (existingIdx >= 0) {
        return curr.map((l, idx) => idx === existingIdx ? { ...l, quantity: String((Number(l.quantity) || 0) + 1) } : l)
      }
      const nextLine = { productBatchId: matchId, quantity: '1', unitPrice: String(match.unitPrice), discount: '0', gstRate: String(match.gstRate ?? 0) }
      if (curr.length === 1 && !curr[0].productBatchId) {
        return [nextLine]
      }
      return [...curr, nextLine]
    })
    setScanCode('')
    return { ok: true, message: `Added ${match.productItemName} (Qty: ${nextQty})` }
  }

  function handleBarcodeScan() {
    if (!scanCode.trim()) {
      setShowQrScanner(true)
      return
    }
    applyScannedCode(scanCode)
  }

  function openReturnModal(sale: Sale) {
    setReturningSale(sale)
    const initial: Record<number, number> = {}
    for (const it of sale.items) {
      initial[it.id] = 0
    }
    setReturnQtys(initial)
    setReturnRefund('0')
    setReturnMethod(sale.paymentMethod || 'Cash')
    setReturnReason('')
    setError(null)
  }

  async function submitSaleReturn(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !returningSale) return
    const itemsPayload = returningSale.items
      .map((it) => ({ saleItemId: it.id, quantity: returnQtys[it.id] ?? 0 }))
      .filter((x) => x.quantity > 0)
    if (itemsPayload.length === 0) {
      setError('Select at least 1 item quantity to return.')
      return
    }
    setReturning(true); setError(null); setNotice(null)
    try {
      await apiRequest(`/api/admin/sales/${returningSale.id}/return`, {
        method: 'POST',
        body: JSON.stringify({
          saleId: returningSale.id,
          reason: returnReason || null,
          refundAmount: Number(returnRefund) || 0,
          refundMethod: returnMethod,
          items: itemsPayload,
        }),
      }, csrfToken)
      setNotice(`Return recorded for ${returningSale.invoiceNumber}. Stock & balances updated.`)
      setReturningSale(null)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to process return.')
    } finally { setReturning(false) }
  }

  function buildWhatsAppInvoiceUrl(sale: Sale) {
    const storeTitle = session.storeName?.trim() || 'Store'
    const itemLines = sale.items.map((it) => `• ${it.productItemName} x${it.quantity} = ${currency.format(it.lineTotal)}`).join('\n')
    const taxLine = session.gstEnabled && sale.totalTaxAmount > 0 ? `\nGST: ${currency.format(sale.totalTaxAmount)}` : ''
    const gstinLine = session.gstEnabled && session.gstin ? `\nGSTIN: ${session.gstin}` : ''
    const text = `${storeTitle}${gstinLine}\nInvoice: ${sale.invoiceNumber}\nCustomer: ${sale.customerName}\nDate: ${formatDate(sale.saleDate)}\n\n${itemLines}${taxLine}\nTotal: ${currency.format(sale.grandTotal)}\nPayment: ${sale.paymentStatus} (${sale.paymentMethod})`
    return `https://wa.me/?text=${encodeURIComponent(text)}`
  }

  const linesTotal = lines.reduce((sum, l) => {
    const qty = Number(l.quantity) || 0
    const price = Number(l.unitPrice) || 0
    const disc = Number(l.discount) || 0
    return sum + Math.max(0, qty * price - disc)
  }, 0)
  const estimatedTax = gstEnabled
    ? lines.reduce((sum, l) => {
        const b = batches.find((x) => x.id === Number(l.productBatchId))
        const rate = Number(l.gstRate) > 0 ? Number(l.gstRate) : (b?.gstRate ?? 0)
        const qty = Number(l.quantity) || 0
        const price = Number(l.unitPrice) || 0
        const disc = Number(l.discount) || 0
        const net = Math.max(0, qty * price - disc)
        return sum + (rate > 0 ? Math.round((net * rate) / 100 * 100) / 100 : 0)
      }, 0)
    : 0
  const grandTotal = linesTotal + estimatedTax + (Number(deliveryCharge) || 0) + (Number(roundOffAmount) || 0)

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
      {!(showCreate || selectedSale || returningSale || showQrScanner) && error && (
        <p className="notice error-notice" role="alert">{error}</p>
      )}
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
                        {!s.items.some((it) => it.returnedQuantity > 0) && (
                          <button className="text-button" type="button" onClick={() => openEditSale(s)}>Edit</button>
                        )}
                        <button className="text-button" type="button" onClick={() => openReturnModal(s)}>Return</button>
                        <a className="text-button" href={buildWhatsAppInvoiceUrl(s)} target="_blank" rel="noreferrer">WhatsApp</a>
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
          <form className="modal-card sale-modal-card admin-form" onSubmit={(e) => void createSale(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">{editingSaleId === null ? 'NEW SALE' : `EDIT SALE · ${editingSaleInvoice}`}</span><h2>{editingSaleId === null ? 'Record POS sale' : 'Edit sale'}</h2></div>
              <button className="text-button" type="button" onClick={() => { setShowCreate(false); setError(null) }}>Close ✕</button>
            </div>
            {!showQrScanner && error && <p className="notice error-notice" role="alert">{error}</p>}
            <div className="admin-form-grid">
              <label>Customer name<input required value={customerName} onChange={(e) => setCustomerName(e.target.value)} /></label>
              <label>Payment method<select value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)}><option value="Cash">Cash</option><option value="Upi">UPI</option><option value="BankTransfer">Bank transfer</option><option value="Cheque">Cheque</option><option value="Other">Other</option></select></label>
              <label>Payment status<select value={paymentStatus} onChange={(e) => setPaymentStatus(e.target.value)}><option value="Received">Received</option><option value="Partial">Partial</option><option value="Credit">Credit</option></select></label>
              <label>Delivery charge (₹)<input type="number" step="0.01" value={deliveryCharge} onChange={(e) => setDeliveryCharge(e.target.value)} /></label>
            </div>
            <div className="sale-scan-bar">
              <input
                placeholder="Enter SKU / QR code or tap Scan QR…"
                value={scanCode}
                onChange={(e) => setScanCode(e.target.value)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter') {
                    e.preventDefault()
                    handleBarcodeScan()
                  }
                }}
              />
              {scanCode.trim() && (
                <button className="secondary-button" type="button" onClick={handleBarcodeScan}>Add</button>
              )}
              <button className="secondary-button" type="button" onClick={() => setShowQrScanner(true)}>Scan QR</button>
            </div>
            <div className="attribute-editor-heading">
              <strong>Line items ({lines.length})</strong>
              <button className="secondary-button" type="button" onClick={() => setLines((c) => [...c, { productBatchId: '', quantity: '', unitPrice: '', discount: '', gstRate: '0' }])}>+ Add item</button>
            </div>
            {lines.length > 0 && (
              <div className={`sale-line-header${gstEnabled ? ' with-gst' : ''}`}>
                <span>Product</span>
                <span>Qty</span>
                <span>Unit price (₹)</span>
                <span>Discount (₹)</span>
                {gstEnabled && <span>GST (%)</span>}
                <span>Line total</span>
                <span />
              </div>
            )}
            {lines.map((line, idx) => {
              const matchedBatch = line.productBatchId ? batches.find((b) => b.id === Number(line.productBatchId)) : null
              const selectedSerialList = (line.serialNumbers ?? '').split(/[\n,]+/).map((s) => s.trim()).filter(Boolean)
              const net = Math.max(0, (Number(line.quantity) || 0) * (Number(line.unitPrice) || 0) - (Number(line.discount) || 0))
              const rowTax = gstEnabled && (Number(line.gstRate) || 0) > 0 ? Math.round((net * (Number(line.gstRate) || 0)) / 100 * 100) / 100 : 0
              const rowTotal = net + rowTax
              return (
                <div key={idx} className="admin-stack" style={{ gap: '6px' }}>
                  <div className={`sale-line-row${gstEnabled ? ' with-gst' : ''}`}>
                    <div className="sale-line-product">
                      <span className="sale-field-label">Product</span>
                      <ProductBatchAutocomplete
                        batches={batches}
                        value={line.productBatchId}
                        onSelect={(b) => {
                          setLines((c) => c.map((x, i) => i === idx
                            ? { ...x, productBatchId: b ? String(b.id) : '', unitPrice: b ? String(b.unitPrice) : '', gstRate: b ? String(b.gstRate ?? 0) : '0', serialNumbers: '' }
                            : x))
                        }}
                      />
                    </div>
                    <div className="sale-field">
                      <span className="sale-field-label">Qty</span>
                      <input required aria-label="Quantity" type="number" min="0.001" step="any" placeholder="Qty" value={line.quantity} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, quantity: e.target.value } : x))} />
                    </div>
                    <div className="sale-field">
                      <span className="sale-field-label">Price (₹)</span>
                      <input required aria-label="Unit price" type="number" step="0.01" min="0" placeholder="Price" value={line.unitPrice} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, unitPrice: e.target.value } : x))} />
                    </div>
                    <div className="sale-field">
                      <span className="sale-field-label">Disc (₹)</span>
                      <input aria-label="Discount" type="number" step="0.01" min="0" placeholder="0" value={line.discount} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, discount: e.target.value } : x))} />
                    </div>
                    {gstEnabled && (
                      <div className="sale-field">
                        <span className="sale-field-label">GST (%)</span>
                        <input aria-label="GST %" type="number" step="0.01" min="0" max="100" placeholder="0" value={line.gstRate} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, gstRate: e.target.value } : x))} />
                      </div>
                    )}
                    <div className="sale-line-footer">
                      <strong className="po-line-total">{currency.format(rowTotal)}</strong>
                      <button className="text-button danger-text" type="button" aria-label="Remove item" title="Remove item" onClick={() => setLines((c) => c.filter((_, i) => i !== idx))}>✕</button>
                    </div>
                  </div>
                  {matchedBatch?.tracksSerial && (
                    <div className="admin-stack" style={{ gap: '6px', padding: '8px 10px', border: '1px solid #e4e9f0', borderRadius: '6px', background: '#f8fafc' }}>
                      <strong style={{ fontSize: '0.75rem', color: '#26364b' }}>
                        Select serial number(s) ({selectedSerialList.length} / {Number(line.quantity) || 0})
                      </strong>
                      {matchedBatch.availableSerials && matchedBatch.availableSerials.length > 0 && (
                        <div className="row-actions" style={{ flexWrap: 'wrap', gap: '8px' }}>
                          {matchedBatch.availableSerials.map((sn) => {
                            const checked = selectedSerialList.includes(sn)
                            return (
                              <label key={sn} className="admin-check-label" style={{ fontSize: '0.8125rem' }}>
                                <input
                                  type="checkbox"
                                  checked={checked}
                                  onChange={(e) => {
                                    const next = e.target.checked
                                      ? [...selectedSerialList, sn]
                                      : selectedSerialList.filter((x) => x !== sn)
                                    setLines((c) => c.map((x, i) => i === idx ? { ...x, serialNumbers: next.join(', ') } : x))
                                  }}
                                />
                                {sn}
                              </label>
                            )
                          })}
                        </div>
                      )}
                      <input
                        placeholder="Or enter comma-separated serial numbers…"
                        value={line.serialNumbers ?? ''}
                        onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, serialNumbers: e.target.value } : x))}
                      />
                    </div>
                  )}
                </div>
              )
            })}
            <div className="po-total-bar">
              <span>
                {gstEnabled
                  ? `Subtotal: ${currency.format(linesTotal)} · GST: ${currency.format(estimatedTax)}`
                  : 'Grand total'}
              </span>
              <strong>{currency.format(grandTotal)}</strong>
            </div>
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={saving || lines.length === 0}>{saving ? 'Saving…' : editingSaleId === null ? 'Complete sale' : 'Save changes'}</button>
              <button className="secondary-button" type="button" onClick={() => setShowCreate(false)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {showQrScanner && (
        <QrScannerModal
          onDetected={(code) => applyScannedCode(code)}
          onClose={() => setShowQrScanner(false)}
        />
      )}

      {selectedSale && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <div className="modal-card admin-stack">
            <div className="panel-heading">
              <div>
                <span className="eyebrow">{session.gstEnabled ? 'TAX INVOICE' : 'INVOICE'}</span>
                <h2>{selectedSale.invoiceNumber} — {selectedSale.customerName}</h2>
                {session.gstEnabled && session.gstin && <small style={{ color: '#6e7c8e' }}>GSTIN: {session.gstin}</small>}
              </div>
              <button className="text-button" type="button" onClick={() => setSelectedSale(null)}>Close ✕</button>
            </div>
            <table className="admin-table">
              <thead><tr><th>Product</th><th>Batch</th><th>Qty</th><th>Unit Price</th><th>Discount</th>{session.gstEnabled && <th>GST</th>}<th>Total</th></tr></thead>
              <tbody>
                {selectedSale.items.map((it) => (
                  <tr key={it.id}>
                    <td>{it.productItemName}</td>
                    <td>{it.batchNumber}</td>
                    <td>{it.quantity}{it.returnedQuantity > 0 ? ` (-${it.returnedQuantity} ret)` : ''}</td>
                    <td>{currency.format(it.unitPrice)}</td>
                    <td>{currency.format(it.discount)}</td>
                    {session.gstEnabled && <td>{currency.format(it.taxAmount)} ({it.gstRate}%)</td>}
                    <td><strong>{currency.format(it.lineTotal + it.taxAmount)}</strong></td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '10px' }}>
              <span>
                {session.gstEnabled && selectedSale.totalTaxAmount > 0 && `GST: ${currency.format(selectedSale.totalTaxAmount)} · `}
                Delivery: {currency.format(selectedSale.deliveryCharge)} · Grand Total: <strong>{currency.format(selectedSale.grandTotal)}</strong>
              </span>
              <div className="row-actions">
                <a className="secondary-button" style={{ display: 'inline-flex', alignItems: 'center' }} href={buildWhatsAppInvoiceUrl(selectedSale)} target="_blank" rel="noreferrer">Share WhatsApp</a>
                <button className="secondary-button" type="button" onClick={() => window.print()}>Print / Save PDF</button>
              </div>
            </div>
          </div>
        </div>
      )}

      {returningSale && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <form className="modal-card admin-form" onSubmit={(e) => void submitSaleReturn(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">SALES RETURN</span><h2>{returningSale.invoiceNumber}</h2></div>
              <button className="text-button" type="button" onClick={() => { setReturningSale(null); setError(null) }}>Close ✕</button>
            </div>
            {error && <p className="notice error-notice" role="alert">{error}</p>}
            <table className="admin-table">
              <thead><tr><th>Product</th><th>Sold / Ret</th><th>Return Qty</th></tr></thead>
              <tbody>
                {returningSale.items.map((it) => {
                  const maxRet = Math.max(0, it.quantity - it.returnedQuantity)
                  return (
                    <tr key={it.id}>
                      <td>{it.productItemName} ({currency.format(it.unitPrice)})</td>
                      <td>{it.quantity} / {it.returnedQuantity}</td>
                      <td>
                        <input
                          type="number"
                          min={0}
                          max={maxRet}
                          value={returnQtys[it.id] ?? 0}
                          onChange={(e) => {
                            const val = Math.min(maxRet, Math.max(0, Number(e.target.value) || 0))
                            setReturnQtys((curr) => {
                              const next = { ...curr, [it.id]: val }
                              const suggested = returningSale.items.reduce((sum, x) => sum + (next[x.id] ?? 0) * x.unitPrice, 0)
                              setReturnRefund(String(Math.round(suggested * 100) / 100))
                              return next
                            })
                          }}
                        />
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
            <div className="admin-form-grid">
              <label>Refund amount (₹)<input type="number" step="0.01" min="0" required value={returnRefund} onChange={(e) => setReturnRefund(e.target.value)} /></label>
              <label>Refund method<select value={returnMethod} onChange={(e) => setReturnMethod(e.target.value)}><option value="Cash">Cash</option><option value="Upi">UPI</option><option value="BankTransfer">Bank transfer</option></select></label>
            </div>
            <label>Reason (optional)<input value={returnReason} onChange={(e) => setReturnReason(e.target.value)} /></label>
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={returning}>{returning ? 'Processing…' : 'Process return'}</button>
              <button className="secondary-button" type="button" onClick={() => setReturningSale(null)}>Cancel</button>
            </div>
          </form>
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
  const [lines, setLines] = useState<{ productBatchId: string; quantity: string; unitPrice: string; discount: string }[]>([])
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
    setCustomerName(''); setDeliveryCharge('0')
    setLines([{ productBatchId: '', quantity: '', unitPrice: '', discount: '' }])
    setShowCreate(true); setError(null); setNotice(null)
  }

  async function createEstimation(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    const parsedItems = lines
      .filter((l) => l.productBatchId && Number(l.quantity) > 0)
      .map((l) => ({
        productBatchId: Number(l.productBatchId),
        quantity: Number(l.quantity),
        unitPrice: Number(l.unitPrice) || 0,
        discount: Number(l.discount) || 0,
      }))
    if (parsedItems.length === 0 || parsedItems.length !== lines.length) {
      setError('Select a product and enter a valid quantity for every item.')
      return
    }
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest('/api/admin/sale-estimations', {
        method: 'POST',
        body: JSON.stringify({
          customerName,
          estimateDate: new Date().toISOString(),
          deliveryCharge: Number(deliveryCharge) || 0,
          roundOffAmount: 0,
          items: parsedItems,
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
      {!showCreate && error && <p className="notice error-notice" role="alert">{error}</p>}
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
              <button className="text-button" type="button" onClick={() => { setShowCreate(false); setError(null) }}>Close ✕</button>
            </div>
            {error && <p className="notice error-notice" role="alert">{error}</p>}
            <div className="admin-form-grid">
              <label>Customer name<input required value={customerName} onChange={(e) => setCustomerName(e.target.value)} /></label>
              <label>Delivery charge (₹)<input type="number" step="0.01" value={deliveryCharge} onChange={(e) => setDeliveryCharge(e.target.value)} /></label>
            </div>
            <div className="attribute-editor-heading">
              <strong>Line items ({lines.length})</strong>
              <button className="secondary-button" type="button" onClick={() => setLines((c) => [...c, { productBatchId: '', quantity: '', unitPrice: '', discount: '' }])}>+ Add item</button>
            </div>
            {lines.length > 0 && (
              <div className="po-line-header">
                <span>Product</span>
                <span>Qty</span>
                <span>Unit price (₹)</span>
                <span>Discount (₹)</span>
                <span>Line total</span>
                <span />
              </div>
            )}
            {lines.map((line, idx) => {
              const rowTotal = Math.max(0, (Number(line.quantity) || 0) * (Number(line.unitPrice) || 0) - (Number(line.discount) || 0))
              return (
                <div key={idx} className="po-line-row">
                  <ProductBatchAutocomplete
                    batches={batches}
                    value={line.productBatchId}
                    onSelect={(b) => {
                      setLines((c) => c.map((x, i) => i === idx
                        ? { ...x, productBatchId: b ? String(b.id) : '', unitPrice: b ? String(b.unitPrice) : '' }
                        : x))
                    }}
                  />
                  <input required aria-label="Quantity" type="number" min="1" placeholder="Qty" value={line.quantity} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, quantity: e.target.value } : x))} />
                  <input required aria-label="Unit price" type="number" step="0.01" min="0" placeholder="Price" value={line.unitPrice} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, unitPrice: e.target.value } : x))} />
                  <input aria-label="Discount" type="number" step="0.01" min="0" placeholder="0" value={line.discount} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, discount: e.target.value } : x))} />
                  <strong className="po-line-total">{currency.format(rowTotal)}</strong>
                  <button className="text-button danger-text" type="button" aria-label="Remove item" title="Remove item" onClick={() => setLines((c) => c.filter((_, i) => i !== idx))}>✕</button>
                </div>
              )
            })}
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


type DailyClosing = {
  id: number
  closingDate: string
  expectedCash: number
  countedCash: number
  difference: number
  notes: string | null
  closedByUsername: string
}

export function DailyClosingScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [date, setDate] = useState(() => new Date().toISOString().slice(0, 10))
  const [expectedCash, setExpectedCash] = useState(0)
  const [countedCash, setCountedCash] = useState('')
  const [notes, setNotes] = useState('')
  const [history, setHistory] = useState<DailyClosing[]>([])
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ date: string; expectedCash: number; history: DailyClosing[] }>(`/api/admin/daily-closings?date=${date}`, { signal: controller.signal })
      .then((res) => {
        setExpectedCash(res.expectedCash)
        setHistory(res.history)
        if (!countedCash) setCountedCash(String(res.expectedCash))
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load daily closing.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [date, refreshKey, countedCash])

  async function closeDay(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest('/api/admin/daily-closings', {
        method: 'POST',
        body: JSON.stringify({
          closingDate: date,
          countedCash: Number(countedCash) || 0,
          notes: notes || null,
        }),
      }, csrfToken)
      setNotice(`Daily closing saved for ${date}.`)
      setNotes('')
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save daily closing.')
    } finally { setSaving(false) }
  }

  const diff = (Number(countedCash) || 0) - expectedCash

  return (
    <AdminModuleShell activeModule="DailyClosing" title="Daily closing" eyebrow="CASH RECONCILIATION" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar"><h2>Closing history ({history.length})</h2></div>
          {loading ? <p className="empty-state">Loading closings…</p> : history.length === 0 ? <p className="empty-state">No daily closings recorded yet.</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Date</th><th>Expected</th><th>Counted</th><th>Difference</th><th>By</th><th>Notes</th></tr></thead>
                <tbody>
                  {history.map((c) => (
                    <tr key={c.id}>
                      <td><strong>{formatDate(c.closingDate)}</strong></td>
                      <td>{currency.format(c.expectedCash)}</td>
                      <td>{currency.format(c.countedCash)}</td>
                      <td><span className={`badge ${c.difference === 0 ? 'success' : c.difference > 0 ? 'info' : 'danger'}`}>{currency.format(c.difference)}</span></td>
                      <td>{c.closedByUsername}</td>
                      <td>{c.notes || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>

        <form className="panel admin-panel admin-form" onSubmit={(e) => void closeDay(e)}>
          <div className="panel-heading"><div><span className="eyebrow">END OF DAY</span><h2>Close cash register</h2></div></div>
          <label>Closing date<input type="date" required value={date} onChange={(e) => { setDate(e.target.value); setCountedCash(''); setLoading(true) }} /></label>
          <div className="kpi-box">
            <span>Expected cash (cash sales − cash expenses − cash refunds)</span>
            <strong>{currency.format(expectedCash)}</strong>
          </div>
          <label>Counted cash (₹)<input type="number" step="0.01" min="0" required value={countedCash} onChange={(e) => setCountedCash(e.target.value)} /></label>
          <div className="kpi-box">
            <span>Difference (Counted − Expected)</span>
            <strong style={{ color: diff === 0 ? '#3a7755' : diff > 0 ? '#2d5f8b' : '#a64646' }}>{currency.format(diff)}</strong>
          </div>
          <label>Notes (optional)<textarea rows={2} placeholder="Any cash overage/shortage notes" value={notes} onChange={(e) => setNotes(e.target.value)} /></label>
          <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save daily closing'}</button>
        </form>
      </div>
    </AdminModuleShell>
  )
}
