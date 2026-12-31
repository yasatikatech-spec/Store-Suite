import { useEffect, useState, type FormEvent } from 'react'
import { apiRequest, currency, formatDate } from '../api'
import { AdminModuleShell } from '../components/AdminModuleShell'
import { ProductAutocomplete } from '../components/ProductBatchAutocomplete'
import { isStaffOnly, type ScreenProps } from '../types'

type PurchaseOrderLine = {
  id: number
  productItemId: number
  productItemName: string
  productItemSku: string
  quantity: number
  costPrice: number
  sellingPrice: number
  deliveryCharge: number
  otherCharge: number
}

type PurchaseOrder = {
  id: number
  orderNumber: string
  supplierName: string
  orderDate: string
  status: string
  supplierPaymentStatus: string
  totalAmount: number
  items: PurchaseOrderLine[]
}

type PagedPOs = {
  items: PurchaseOrder[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

type Expense = {
  id: number
  expenseCategoryId: number
  categoryName: string
  description: string
  amount: number
  expenseDate: string
  paymentMethod: string
  paidByPartnerId: number | null
  paidByPartnerName: string | null
  notes: string | null
}

type ExpenseCategory = { id: number; name: string; description: string | null }

type BankTransaction = {
  id: number
  transactionDate: string
  type: 'Deposit' | 'Withdrawal' | string
  amount: number
  description: string
  referenceNumber: string | null
}

type BankSummary = {
  totalDeposits: number
  totalWithdrawals: number
  currentBalance: number
  transactions: BankTransaction[]
}

export function PurchaseOrdersScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [data, setData] = useState<PagedPOs | null>(null)
  const [products, setProducts] = useState<{ id: number; name: string; sku: string }[]>([])
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [searchInput, setSearchInput] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  const [showCreate, setShowCreate] = useState(false)
  const [supplierName, setSupplierName] = useState('')
  const [lines, setLines] = useState<{ productItemId: string; quantity: string; costPrice: string; sellingPrice: string }[]>([])
  const [saving, setSaving] = useState(false)
  const [returningPo, setReturningPo] = useState<PurchaseOrder | null>(null)
  const [poReturnQtys, setPoReturnQtys] = useState<Record<number, number>>({})
  const [poReturnReason, setPoReturnReason] = useState('')
  const [returningPoSaving, setReturningPoSaving] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    const query = new URLSearchParams({ page: String(page), pageSize: '25' })
    if (search) query.set('search', search)
    apiRequest<PagedPOs>(`/api/admin/purchase-orders?${query}`, { signal: controller.signal })
      .then(setData)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load purchase orders.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [page, search, refreshKey])

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ products: { id: number; name: string; sku: string }[] }>('/api/admin/purchase-orders/lookups', { signal: controller.signal })
      .then((res) => setProducts(res.products))
      .catch(() => {})
    return () => controller.abort()
  }, [])

  function openNew() {
    setSupplierName('')
    setLines([{ productItemId: '', quantity: '', costPrice: '', sellingPrice: '' }])
    setShowCreate(true); setError(null); setNotice(null)
  }

  async function createPo(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    const parsedItems = lines
      .filter((l) => l.productItemId && Number(l.quantity) > 0)
      .map((l) => ({
        productItemId: Number(l.productItemId),
        quantity: Number(l.quantity),
        costPrice: Number(l.costPrice) || 0,
        sellingPrice: Number(l.sellingPrice) || 0,
        deliveryCharge: 0,
        otherCharge: 0,
      }))
    if (parsedItems.length === 0 || parsedItems.length !== lines.length) {
      setError('Select a product and enter a valid quantity for every line item.')
      return
    }
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest('/api/admin/purchase-orders', {
        method: 'POST',
        body: JSON.stringify({
          supplierName,
          orderDate: new Date().toISOString(),
          items: parsedItems,
        }),
      }, csrfToken)
      setNotice('Purchase order created.'); setShowCreate(false); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create purchase order.')
    } finally { setSaving(false) }
  }

  function openPoReturn(po: PurchaseOrder) {
    setReturningPo(po)
    const initial: Record<number, number> = {}
    for (const it of po.items) initial[it.id] = 0
    setPoReturnQtys(initial)
    setPoReturnReason('')
    setError(null)
  }

  async function submitPoReturn(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !returningPo) return
    const items = returningPo.items
      .map((it) => ({ purchaseOrderItemId: it.id, quantity: poReturnQtys[it.id] ?? 0 }))
      .filter((x) => x.quantity > 0)
    if (items.length === 0) {
      setError('Select at least 1 item quantity to return to supplier.')
      return
    }
    setReturningPoSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest(`/api/admin/purchase-orders/${returningPo.id}/return`, {
        method: 'POST',
        body: JSON.stringify({
          purchaseOrderId: returningPo.id,
          reason: poReturnReason || 'Supplier return',
          requestId: crypto.randomUUID(),
          items,
        }),
      }, csrfToken)
      setNotice(`Supplier return recorded for ${returningPo.orderNumber}. Stock & balances updated.`)
      setReturningPo(null)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to process supplier return.')
    } finally { setReturningPoSaving(false) }
  }

  async function receivePo(po: PurchaseOrder) {
    if (!csrfToken || !window.confirm(`Mark ${po.orderNumber} as received and create inventory batches?`)) return
    try {
      await apiRequest(`/api/admin/purchase-orders/${po.id}/receive`, {
        method: 'POST',
        body: JSON.stringify({
          lineItems: po.items.map((it) => ({
            purchaseOrderItemId: it.id,
            sellingPrice: it.sellingPrice,
            deliveryCharge: it.deliveryCharge,
            otherCharge: it.otherCharge,
          })),
        }),
      }, csrfToken)
      setNotice(`${po.orderNumber} received into stock.`); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to receive PO.')
    }
  }

  async function cancelPo(po: PurchaseOrder) {
    if (!csrfToken || !window.confirm(`Cancel ${po.orderNumber}?`)) return
    try {
      await apiRequest(`/api/admin/purchase-orders/${po.id}/cancel`, { method: 'POST', body: '{}' }, csrfToken)
      setNotice(`${po.orderNumber} cancelled.`); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to cancel PO.')
    }
  }

  async function deletePo(po: PurchaseOrder) {
    if (!csrfToken || !window.confirm(`Delete ${po.orderNumber}?`)) return
    try {
      await apiRequest<void>(`/api/admin/purchase-orders/${po.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Purchase order deleted.'); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete PO.')
    }
  }

  return (
    <AdminModuleShell
      activeModule="PurchaseOrders"
      title="Purchase orders"
      eyebrow="PROCUREMENT"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={<button className="primary-button" type="button" style={{ padding: '0 16px' }} onClick={openNew}>+ New purchase order</button>}
    >
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <section className="panel admin-panel">
        <div className="admin-toolbar">
          <form className="admin-filters" onSubmit={(e) => { e.preventDefault(); setPage(1); setSearch(searchInput.trim()); setLoading(true) }}>
            <input placeholder="Search PO # or supplier…" value={searchInput} onChange={(e) => setSearchInput(e.target.value)} />
            <button className="secondary-button" type="submit">Search</button>
          </form>
          <span className="date-label">{data?.totalCount ?? 0} orders</span>
        </div>
        {loading ? <p className="empty-state">Loading purchase orders…</p> : !data?.items.length ? <p className="empty-state">No purchase orders found.</p> : (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>PO #</th><th>Date</th><th>Supplier</th><th>Total</th><th>Status</th><th>Payment</th><th /></tr></thead>
                <tbody>
                  {data.items.map((po) => (
                    <tr key={po.id}>
                      <td><strong>{po.orderNumber}</strong><small>{po.items.length} item(s)</small></td>
                      <td>{formatDate(po.orderDate)}</td>
                      <td>{po.supplierName}</td>
                      <td><strong>{currency.format(po.totalAmount)}</strong></td>
                      <td><span className={`badge ${po.status === 'Received' ? 'success' : po.status === 'Cancelled' ? 'danger' : 'warn'}`}>{po.status}</span></td>
                      <td><span className={`badge ${po.supplierPaymentStatus === 'Paid' ? 'success' : 'warn'}`}>{po.supplierPaymentStatus}</span></td>
                      <td className="row-actions">
                        {(po.status === 'Draft' || po.status === 'Ordered') && (
                          <>
                            <button className="text-button" type="button" onClick={() => void receivePo(po)}>Receive</button>
                            <button className="text-button danger-text" type="button" onClick={() => void cancelPo(po)}>Cancel</button>
                          </>
                        )}
                        {po.status === 'Received' && (
                          <button className="text-button" type="button" onClick={() => openPoReturn(po)}>Return</button>
                        )}
                        <button className="text-button danger-text" type="button" onClick={() => void deletePo(po)}>Delete</button>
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
          <form className="modal-card admin-form" style={{ width: 'min(100%, 820px)' }} onSubmit={(e) => void createPo(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">NEW PURCHASE ORDER</span><h2>Create purchase order</h2></div>
              <button className="text-button" type="button" onClick={() => setShowCreate(false)}>Close ✕</button>
            </div>
            <label>Supplier name<input required placeholder="e.g. Broadway Distributors" value={supplierName} onChange={(e) => setSupplierName(e.target.value)} /></label>
            <div className="attribute-editor-heading">
              <strong>Line items ({lines.length})</strong>
              <button className="secondary-button" type="button" onClick={() => setLines((c) => [...c, { productItemId: '', quantity: '', costPrice: '', sellingPrice: '' }])}>+ Add item</button>
            </div>
            {products.length === 0 && (
              <p className="notice">No products found yet. Add a product in Products first.</p>
            )}
            {lines.length > 0 && (
              <div className="po-line-header">
                <span>Product</span>
                <span>Qty</span>
                <span>Unit cost (₹)</span>
                <span>Selling price (₹)</span>
                <span>Line total</span>
                <span />
              </div>
            )}
            {lines.map((line, idx) => (
              <div key={idx} className="po-line-row">
                <ProductAutocomplete
                  products={products}
                  value={line.productItemId}
                  onSelect={(p) => setLines((c) => c.map((x, i) => i === idx ? { ...x, productItemId: p ? String(p.id) : '' } : x))}
                />
                <input required aria-label="Quantity" type="number" min="1" placeholder="Qty" value={line.quantity} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, quantity: e.target.value } : x))} />
                <input required aria-label="Unit cost" type="number" step="0.01" min="0" placeholder="Cost" value={line.costPrice} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, costPrice: e.target.value } : x))} />
                <input required aria-label="Selling price" type="number" step="0.01" min="0" placeholder="Sell" value={line.sellingPrice} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, sellingPrice: e.target.value } : x))} />
                <strong className="po-line-total">{currency.format((Number(line.quantity) || 0) * (Number(line.costPrice) || 0))}</strong>
                <button className="text-button danger-text" type="button" aria-label="Remove item" title="Remove item" onClick={() => setLines((c) => c.filter((_, i) => i !== idx))}>✕</button>
              </div>
            ))}
            <div className="po-total-bar">
              <span>Estimated PO total</span>
              <strong>{currency.format(lines.reduce((sum, l) => sum + (Number(l.quantity) || 0) * (Number(l.costPrice) || 0), 0))}</strong>
            </div>
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={saving || lines.length === 0}>{saving ? 'Saving…' : 'Create PO'}</button>
              <button className="secondary-button" type="button" onClick={() => setShowCreate(false)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {returningPo && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <form className="modal-card admin-form" onSubmit={(e) => void submitPoReturn(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">SUPPLIER RETURN</span><h2>{returningPo.orderNumber} — {returningPo.supplierName}</h2></div>
              <button className="text-button" type="button" onClick={() => setReturningPo(null)}>Close ✕</button>
            </div>
            <table className="admin-table">
              <thead><tr><th>Product</th><th>Purchased Qty</th><th>Return Qty</th></tr></thead>
              <tbody>
                {returningPo.items.map((it) => (
                  <tr key={it.id}>
                    <td>{it.productItemName}</td>
                    <td>{it.quantity}</td>
                    <td>
                      <input
                        type="number"
                        min={0}
                        max={it.quantity}
                        value={poReturnQtys[it.id] ?? 0}
                        onChange={(e) => setPoReturnQtys((c) => ({ ...c, [it.id]: Math.min(it.quantity, Math.max(0, Number(e.target.value) || 0)) }))}
                      />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            <label>Reason<input required placeholder="Damaged / excess stock" value={poReturnReason} onChange={(e) => setPoReturnReason(e.target.value)} /></label>
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={returningPoSaving}>{returningPoSaving ? 'Processing…' : 'Submit return'}</button>
              <button className="secondary-button" type="button" onClick={() => setReturningPo(null)}>Cancel</button>
            </div>
          </form>
        </div>
      )}
    </AdminModuleShell>
  )
}

export function ExpensesScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [expenses, setExpenses] = useState<Expense[]>([])
  const [categories, setCategories] = useState<ExpenseCategory[]>([])
  const [partners, setPartners] = useState<{ id: number; name: string }[]>([])
  const [catId, setCatId] = useState('')
  const [description, setDescription] = useState('')
  const [amount, setAmount] = useState('')
  const [paymentMethod, setPaymentMethod] = useState('Cash')
  const [paidByPartnerId, setPaidByPartnerId] = useState('')
  const [newCatName, setNewCatName] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ expenses: Expense[]; categories: ExpenseCategory[]; partners: { id: number; name: string }[] }>('/api/admin/expenses', { signal: controller.signal })
      .then((res) => {
        setExpenses(res.expenses); setCategories(res.categories); setPartners(res.partners)
        if (!catId && res.categories[0]) setCatId(String(res.categories[0].id))
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load expenses.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey, catId])

  async function createExpense(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest('/api/admin/expenses', {
        method: 'POST',
        body: JSON.stringify({
          expenseCategoryId: Number(catId),
          description,
          amount: Number(amount),
          expenseDate: new Date().toISOString(),
          paymentMethod,
          paidByPartnerId: paidByPartnerId ? Number(paidByPartnerId) : null,
        }),
      }, csrfToken)
      setNotice('Expense recorded.'); setDescription(''); setAmount(''); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to record expense.')
    } finally { setSaving(false) }
  }

  async function createCategory(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !newCatName.trim()) return
    try {
      await apiRequest('/api/admin/expenses/categories', { method: 'POST', body: JSON.stringify({ name: newCatName.trim() }) }, csrfToken)
      setNewCatName(''); setNotice('Expense category added.'); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to add category.')
    }
  }

  async function deleteExpense(id: number) {
    if (!csrfToken || !window.confirm('Delete this expense?')) return
    try {
      await apiRequest<void>(`/api/admin/expenses/${id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Expense deleted.'); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed.')
    }
  }

  return (
    <AdminModuleShell activeModule="Expenses" title="Expenses" eyebrow="OPERATING COSTS" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar"><h2>{expenses.length} expenses</h2></div>
          {loading ? <p className="empty-state">Loading expenses…</p> : expenses.length === 0 ? <p className="empty-state">No expenses recorded.</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Date</th><th>Category</th><th>Description</th><th>Paid By</th><th>Amount</th><th /></tr></thead>
                <tbody>
                  {expenses.map((ex) => (
                    <tr key={ex.id}>
                      <td>{formatDate(ex.expenseDate)}</td>
                      <td><span className="badge">{ex.categoryName}</span></td>
                      <td>{ex.description}</td>
                      <td>{ex.paidByPartnerName || ex.paymentMethod}</td>
                      <td><strong>{currency.format(ex.amount)}</strong></td>
                      <td><button className="text-button danger-text" type="button" onClick={() => void deleteExpense(ex.id)}>Delete</button></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <div className="admin-stack">
          <form className="panel admin-panel admin-form" onSubmit={(e) => void createExpense(e)}>
            <div className="panel-heading"><div><span className="eyebrow">NEW EXPENSE</span><h2>Record expense</h2></div></div>
            <label>Category<select required value={catId} onChange={(e) => setCatId(e.target.value)}>{categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}</select></label>
            <label>Description<input required value={description} onChange={(e) => setDescription(e.target.value)} /></label>
            <div className="admin-form-grid">
              <label>Amount (₹)<input type="number" step="0.01" min="0.01" required value={amount} onChange={(e) => setAmount(e.target.value)} /></label>
              <label>Method<select value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)}><option value="Cash">Cash</option><option value="Upi">UPI</option><option value="BankTransfer">Bank transfer</option><option value="Cheque">Cheque</option><option value="Other">Other</option></select></label>
            </div>
            <label>Paid by partner (optional)<select value={paidByPartnerId} onChange={(e) => setPaidByPartnerId(e.target.value)}><option value="">Store cash / business</option>{partners.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}</select></label>
            <button className="primary-button" type="submit" disabled={saving}>Record expense</button>
          </form>
          <form className="panel admin-panel admin-form" onSubmit={(e) => void createCategory(e)}>
            <div className="panel-heading"><div><span className="eyebrow">CATEGORIES</span><h2>Add expense category</h2></div></div>
            <div style={{ display: 'flex', gap: '8px' }}>
              <input placeholder="Category name" value={newCatName} onChange={(e) => setNewCatName(e.target.value)} style={{ flex: 1 }} />
              <button className="secondary-button" type="submit">Add</button>
            </div>
          </form>
        </div>
      </div>
    </AdminModuleShell>
  )
}

export function BankTransactionsScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [summary, setSummary] = useState<BankSummary | null>(null)
  const [type, setType] = useState<'In' | 'Out'>('In')
  const [amount, setAmount] = useState('')
  const [description, setDescription] = useState('')
  const [referenceNumber, setReferenceNumber] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<BankSummary>('/api/admin/bank-transactions', { signal: controller.signal })
      .then(setSummary)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load bank ledger.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  async function createTx(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest('/api/admin/bank-transactions', {
        method: 'POST',
        body: JSON.stringify({
          transactionDate: new Date().toISOString(),
          type,
          amount: Number(amount),
          description,
          referenceNumber: referenceNumber || null,
        }),
      }, csrfToken)
      setNotice('Transaction recorded.'); setAmount(''); setDescription(''); setReferenceNumber('')
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to record transaction.')
    } finally { setSaving(false) }
  }

  async function deleteTx(id: number) {
    if (!csrfToken || !window.confirm('Delete this bank transaction?')) return
    try {
      await apiRequest<void>(`/api/admin/bank-transactions/${id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Transaction deleted.'); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed.')
    }
  }

  return (
    <AdminModuleShell activeModule="BankTransactions" title="Bank ledger" eyebrow="TREASURY" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      {summary && (
        <div className="kpi-strip" style={{ marginBottom: '16px' }}>
          <div className="kpi-box"><span>Total deposits</span><strong>{currency.format(summary.totalDeposits)}</strong></div>
          <div className="kpi-box"><span>Total withdrawals</span><strong>{currency.format(summary.totalWithdrawals)}</strong></div>
          <div className="kpi-box"><span>Current balance</span><strong>{currency.format(summary.currentBalance)}</strong></div>
        </div>
      )}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar"><h2>Transactions ({summary?.transactions.length ?? 0})</h2></div>
          {loading ? <p className="empty-state">Loading transactions…</p> : !summary?.transactions.length ? <p className="empty-state">No bank transactions yet.</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Date</th><th>Type</th><th>Description</th><th>Ref</th><th>Amount</th><th /></tr></thead>
                <tbody>
                  {summary.transactions.map((tx) => (
                    <tr key={tx.id}>
                      <td>{formatDate(tx.transactionDate)}</td>
                      <td><span className={`badge ${tx.type === 'In' ? 'success' : 'danger'}`}>{tx.type === 'In' ? 'Deposit (In)' : 'Withdrawal (Out)'}</span></td>
                      <td>{tx.description}</td>
                      <td>{tx.referenceNumber || '—'}</td>
                      <td><strong>{currency.format(tx.amount)}</strong></td>
                      <td><button className="text-button danger-text" type="button" onClick={() => void deleteTx(tx.id)}>Delete</button></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <form className="panel admin-panel admin-form" onSubmit={(e) => void createTx(e)}>
          <div className="panel-heading"><div><span className="eyebrow">NEW ENTRY</span><h2>Record bank entry</h2></div></div>
          <div className="admin-form-grid">
            <label>Type<select value={type} onChange={(e) => setType(e.target.value === 'Out' ? 'Out' : 'In')}><option value="In">Deposit (In)</option><option value="Out">Withdrawal (Out)</option></select></label>
            <label>Amount (₹)<input type="number" step="0.01" min="0.01" required value={amount} onChange={(e) => setAmount(e.target.value)} /></label>
          </div>
          <label>Description<input required value={description} onChange={(e) => setDescription(e.target.value)} /></label>
          <label>Reference #<input value={referenceNumber} onChange={(e) => setReferenceNumber(e.target.value)} /></label>
          <button className="primary-button" type="submit" disabled={saving}>Save transaction</button>
        </form>
      </div>
    </AdminModuleShell>
  )
}

type ReportTab = 'stock' | 'sales' | 'purchases' | 'profit-loss' | 'cash-flow' | 'gst'

export function ReportsScreen({ session, onSignOut, onNavigate }: ScreenProps) {
  const staffOnly = isStaffOnly(session)
  const hasReportSub = (key: string) => {
    const mods = session.modules
    const hasGranular = mods.some((m) => m.startsWith('Report') && m !== 'Reports')
    return !hasGranular || mods.includes(key)
  }
  const availableTabs: [ReportTab, string][] = [
    ...(hasReportSub('ReportStock') ? [['stock', 'Stock'] as [ReportTab, string]] : []),
    ...(hasReportSub('ReportSales') ? [['sales', 'Sales'] as [ReportTab, string]] : []),
    ...(hasReportSub('ReportPurchases') ? [['purchases', 'Purchases'] as [ReportTab, string]] : []),
    ...(!staffOnly && hasReportSub('ReportProfitLoss') ? [['profit-loss', 'Profit & Loss'] as [ReportTab, string]] : []),
    ...(hasReportSub('ReportCashFlow') ? [['cash-flow', 'Cash Flow'] as [ReportTab, string]] : []),
    ...(session.gstEnabled && hasReportSub('ReportGst') ? [['gst', 'GST'] as [ReportTab, string]] : []),
  ]
  const [selectedTab, setTab] = useState<ReportTab>(() => availableTabs[0]?.[0] ?? 'stock')
  const tab = availableTabs.some(([k]) => k === selectedTab) ? selectedTab : (availableTabs[0]?.[0] ?? 'stock')
  const [fromDate, setFromDate] = useState(() => new Date(Date.now() - 30 * 86400000).toISOString().slice(0, 10))
  const [toDate, setToDate] = useState(() => new Date().toISOString().slice(0, 10))
  const [rows, setRows] = useState<Record<string, unknown>[]>([])
  const [cashFlow, setCashFlow] = useState<Record<string, unknown> | null>(null)
  const [loading, setLoading] = useState(availableTabs.length > 0)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (availableTabs.length === 0) return
    const controller = new AbortController()
    const query = tab === 'stock' ? '' : `?fromDate=${fromDate}&toDate=${toDate}`
    apiRequest<unknown>(`/api/admin/reports/${tab}${query}`, { signal: controller.signal })
      .then((res) => {
        if (tab === 'cash-flow') {
          setCashFlow(res as Record<string, unknown>)
          setRows([])
        } else {
          setCashFlow(null)
          setRows(Array.isArray(res) ? (res as Record<string, unknown>[]) : [])
        }
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load report.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [tab, fromDate, toDate, availableTabs.length])

  const columns = rows.length > 0 ? Object.keys(rows[0]) : []
  const exportQuery = new URLSearchParams({ tab, ...(tab !== 'stock' ? { fromDate, toDate } : {}) }).toString()

  return (
    <AdminModuleShell
      activeModule="Reports"
      title="Business reports"
      eyebrow="ANALYTICS"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={
        availableTabs.length > 0 ? (
          <div className="row-actions">
            {tab !== 'cash-flow' && (
              <a className="secondary-button" style={{ display: 'inline-flex', alignItems: 'center' }} href={`/api/admin/reports/export?${exportQuery}`} download>Export Excel</a>
            )}
            <button className="secondary-button" type="button" onClick={() => window.print()}>Print / Save PDF</button>
          </div>
        ) : undefined
      }
    >
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      <section className="panel admin-panel">
        {availableTabs.length === 0 ? (
          <p className="empty-state">No reports are enabled on your current subscription plan.</p>
        ) : (
          <>
            <div className="tab-bar">
              {availableTabs.map(([key, label]) => (
                <button key={key} type="button" className={`tab-btn${tab === key ? ' active' : ''}`} onClick={() => { setTab(key); setLoading(true); setError(null) }}>{label}</button>
              ))}
            </div>
        {tab !== 'stock' && (
          <div className="admin-toolbar">
            <div className="admin-filters">
              <label style={{ fontSize: '0.6875rem', color: '#536174' }}>From <input type="date" value={fromDate} onChange={(e) => { setFromDate(e.target.value); setLoading(true) }} /></label>
              <label style={{ fontSize: '0.6875rem', color: '#536174' }}>To <input type="date" value={toDate} onChange={(e) => { setToDate(e.target.value); setLoading(true) }} /></label>
            </div>
          </div>
        )}
        {loading ? <p className="empty-state">Generating report…</p> : cashFlow ? (
          <div className="kpi-strip">
            {Object.entries(cashFlow).filter(([, v]) => typeof v === 'number').map(([k, v]) => (
              <div key={k} className="kpi-box"><span>{k}</span><strong>{currency.format(v as number)}</strong></div>
            ))}
          </div>
        ) : rows.length === 0 ? <p className="empty-state">No records in this period.</p> : (
          <div className="admin-table-wrap">
            <table className="admin-table">
              <thead><tr>{columns.map((c) => <th key={c}>{c}</th>)}</tr></thead>
              <tbody>
                {rows.map((row, idx) => (
                  <tr key={idx}>
                    {columns.map((c) => (
                      <td key={c}>
                        {typeof row[c] === 'number' && /amount|total|price|cost|profit|revenue|balance|value|charge/i.test(c)
                          ? currency.format(row[c] as number)
                          : String(row[c] ?? '—')}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
          </>
        )}
      </section>
    </AdminModuleShell>
  )
}
