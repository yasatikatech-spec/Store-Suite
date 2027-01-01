import { useEffect, useState, type FormEvent } from 'react'
import { apiRequest, currency, formatDate, getTenantSlug, integerCurrency } from '../api'
import { AdminModuleShell } from '../components/AdminModuleShell'
import { isStaffOnly } from '../types'
import type {
  AdminCategory,
  AdminCategoryList,
  AdminCategoryLookups,
  AdminFeedbackPhoto,
  AdminProductType,
  AdminProductTypeAttribute,
  AdminReviewPage,
  AdminStockAlertGroup,
  Dashboard,
  DashboardMonth,
  ScreenProps,
} from '../types'

const dashboardDateLabel = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium' }).format(new Date())

function TrendChart({
  title,
  points,
  emptyMessage,
  emptyActionLabel,
  onEmptyAction,
}: {
  title: string
  points: DashboardMonth[]
  emptyMessage: string
  emptyActionLabel?: string
  onEmptyAction?: () => void
}) {
  const hasData = points.some((point) => point.value > 0)
  const maxValue = Math.max(1, ...points.map((point) => point.value))
  const plottedPoints = points.map((point, index) => {
    const x = points.length < 2 ? 320 : 24 + index * (592 / (points.length - 1))
    const y = 172 - (point.value / maxValue) * 142
    return `${x},${y}`
  }).join(' ')

  return (
    <section className="panel trend-panel" aria-label={title}>
      <div className="panel-heading">
        <div>
          <span className="eyebrow">OVERVIEW</span>
          <h2>{title}</h2>
        </div>
        <span className="panel-period">Last 6 months</span>
      </div>
      {!hasData ? (
        <div className="chart-empty-state">
          <p className="empty-state" style={{ margin: 0 }}>{emptyMessage}</p>
          {emptyActionLabel && onEmptyAction && (
            <button className="secondary-button" type="button" onClick={onEmptyAction}>{emptyActionLabel}</button>
          )}
        </div>
      ) : (
        <svg className="trend-chart" viewBox="0 0 640 220" role="img" aria-label={`${title} monthly trend`}>
          {[30, 78, 126, 174].map((y) => <line key={y} x1="20" x2="620" y1={y} y2={y} className="chart-gridline" />)}
          <polyline points={plottedPoints} className="chart-line" />
          {points.map((point, index) => {
            const x = points.length < 2 ? 320 : 24 + index * (592 / (points.length - 1))
            const y = 172 - (point.value / maxValue) * 142
            return (
              <g key={point.label}>
                <circle cx={x} cy={y} r="4" className="chart-dot" />
                <text x={x} y="204" className="chart-label" textAnchor="middle">{point.label}</text>
              </g>
            )
          })}
        </svg>
      )}
    </section>
  )
}

function Metric({ label, value, detail, tone }: { label: string; value: string; detail: string; tone: string }) {
  return (
    <article className={`metric-card tone-${tone}`}>
      <span className="metric-accent" />
      <span className="metric-label">{label}</span>
      <strong className="metric-value">{value}</strong>
      <span className="metric-detail">{detail}</span>
    </article>
  )
}

function formatDelta(current: number, previous: number): { text: string; tone: 'up' | 'down' | 'flat' } {
  const diff = current - previous
  if (diff === 0) return { text: 'No change vs prev', tone: 'flat' }
  const sign = diff > 0 ? '+' : '−'
  const absFormatted = integerCurrency.format(Math.abs(diff))
  if (previous > 0) {
    const pct = Math.round((Math.abs(diff) * 100) / previous)
    return { text: `${sign}${absFormatted} (${sign}${pct}%)`, tone: diff > 0 ? 'up' : 'down' }
  }
  return { text: `${sign}${absFormatted}`, tone: diff > 0 ? 'up' : 'down' }
}

type DatePreset = 'today' | 'week' | 'month' | 'custom'

export function DashboardScreen({ session, onSignOut, onNavigate }: ScreenProps) {
  const [dashboard, setDashboard] = useState<Dashboard | null>(null)
  const [preset, setPreset] = useState<DatePreset>('month')
  const [fromDate, setFromDate] = useState(() => new Date(new Date().getFullYear(), new Date().getMonth(), 1).toISOString().slice(0, 10))
  const [toDate, setToDate] = useState(() => new Date().toISOString().slice(0, 10))
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (preset === 'custom' && (!fromDate || !toDate)) return
    const controller = new AbortController()
    const query = new URLSearchParams({ preset })
    if (preset === 'custom') {
      query.set('fromDate', fromDate)
      query.set('toDate', toDate)
    }
    apiRequest<Dashboard>(`/api/admin/dashboard?${query}`, { signal: controller.signal })
      .then((res) => { setDashboard(res); setError(null) })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load the dashboard.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [preset, fromDate, toDate])

  const staffOnly = isStaffOnly(session)
  const hasOnlineStore = ['OnlineStore', 'Banners', 'Combos', 'Coupons', 'Reviews', 'FeedbackPhotos', 'StockAlerts'].some((m) =>
    session.modules.includes(m),
  )
  const tenantSlug = getTenantSlug()
  const configuredStorefrontBase = (import.meta.env.VITE_STOREFRONT_URL as string | undefined)?.trim().replace(/\/+$/, '')
    || (window.location.hostname === 'store-suite.vercel.app' ? 'https://store-suite-onlinestore.vercel.app' : '')
  const rawDashboardStoreUrl = dashboard?.storeUrl?.trim()
  const normalizedDashboardStoreUrl = rawDashboardStoreUrl
    ? (/^https?:\/\//i.test(rawDashboardStoreUrl) ? rawDashboardStoreUrl : `https://${rawDashboardStoreUrl}`)
    : null
  const isLocalhost = window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1'
  const hasAdminSubdomain = window.location.host.startsWith('admin.')
  const defaultStoreUrl = isLocalhost
    ? `http://localhost:5173/${tenantSlug ? `?tenant=${encodeURIComponent(tenantSlug)}` : ''}`
    : configuredStorefrontBase
      ? `${configuredStorefrontBase}/${tenantSlug ? `?tenant=${encodeURIComponent(tenantSlug)}` : ''}`
      : hasAdminSubdomain
        ? `${window.location.protocol}//${window.location.host.replace(/^admin\./, '')}/${tenantSlug ? `?tenant=${encodeURIComponent(tenantSlug)}` : ''}`
        : null
  const storeUrl = hasOnlineStore ? (normalizedDashboardStoreUrl || defaultStoreUrl) : null

  return (
    <AdminModuleShell
      activeModule="Dashboard"
      title="Dashboard"
      eyebrow="YOUR BUSINESS AT A GLANCE"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={
        <>
          {storeUrl && <a className="store-link" href={storeUrl} target="_blank" rel="noreferrer">View storefront ↗</a>}
          <span className="date-label">{dashboardDateLabel}</span>
        </>
      }
    >
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {loading && <p className="notice" role="status">Loading dashboard data…</p>}
      {hasOnlineStore && (
        storeUrl ? (
          <p className="notice" style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '12px', marginBottom: '16px', flexWrap: 'wrap' }}>
            <span><strong>Online store URL:</strong> <a className="store-link" href={storeUrl} target="_blank" rel="noreferrer">{storeUrl}</a></span>
            <a className="text-button" href={storeUrl} target="_blank" rel="noreferrer">Open store ↗</a>
          </p>
        ) : (
          <p className="notice" style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '12px', marginBottom: '16px', flexWrap: 'wrap' }}>
            <span><strong>Online store URL not set:</strong> Add your storefront URL in <strong>Online store settings</strong> (or set <code>VITE_STOREFRONT_URL</code>).</span>
            <button className="text-button" type="button" onClick={() => onNavigate('/online-store-settings')}>Set Storefront URL →</button>
          </p>
        )
      )}
      {dashboard && (
        <>
          <div className="dashboard-toolbar-row">
            {(session.modules.includes('Sales') || session.modules.includes('PurchaseOrders') || session.modules.includes('Products')) && (
              <div className="quick-actions-bar" style={{ marginBottom: 0 }} aria-label="Quick actions">
                {session.modules.includes('Sales') && (
                  <button className="primary-button" style={{ minHeight: '38px', marginTop: 0, padding: '0 16px' }} type="button" onClick={() => onNavigate('/sales')}>+ New sale</button>
                )}
                {session.modules.includes('PurchaseOrders') && (
                  <button className="secondary-button" type="button" onClick={() => onNavigate('/purchase-orders')}>+ New purchase</button>
                )}
                {session.modules.includes('Products') && (
                  <button className="secondary-button" type="button" onClick={() => onNavigate('/products')}>+ Add product</button>
                )}
              </div>
            )}
            <div className="dashboard-date-filter" role="group" aria-label="Insights date filter">
              {([
                ['today', 'Today'],
                ['week', 'This week'],
                ['month', 'This month'],
                ['custom', 'Custom'],
              ] as [DatePreset, string][]).map(([key, label]) => (
                <button
                  key={key}
                  type="button"
                  className={`tab-btn${preset === key ? ' active' : ''}`}
                  onClick={() => { setPreset(key); setLoading(true) }}
                >
                  {label}
                </button>
              ))}
              {preset === 'custom' && (
                <div className="dashboard-custom-dates">
                  <input type="date" aria-label="From date" value={fromDate} onChange={(e) => { setFromDate(e.target.value); setLoading(true) }} />
                  <span>to</span>
                  <input type="date" aria-label="To date" value={toDate} onChange={(e) => { setToDate(e.target.value); setLoading(true) }} />
                </div>
              )}
            </div>
          </div>

          <section className="metric-grid" aria-label="Business summary">
            <Metric label="Today's sales" value={integerCurrency.format(dashboard.todaySalesTotal)} detail={`${dashboard.todaySalesCount} transactions`} tone="violet" />
            <Metric label="This month" value={integerCurrency.format(dashboard.monthSalesTotal)} detail={`${dashboard.monthSalesCount} transactions`} tone="teal" />
            {!staffOnly && (
              <>
                <Metric label="Today's gross profit" value={integerCurrency.format(dashboard.todayGrossProfit ?? 0)} detail={`Net ${integerCurrency.format(dashboard.todayNetSales ?? 0)} · Cost ${integerCurrency.format(dashboard.todayCostOfGoodsSold ?? 0)}`} tone="green" />
                <Metric label="Month gross profit" value={integerCurrency.format(dashboard.monthGrossProfit ?? 0)} detail={`Net ${integerCurrency.format(dashboard.monthNetSales ?? 0)} · Cost ${integerCurrency.format(dashboard.monthCostOfGoodsSold ?? 0)}`} tone="teal" />
              </>
            )}
            <Metric label="Expenses this month" value={integerCurrency.format(dashboard.monthExpensesTotal ?? 0)} detail="operating & sale expenses" tone="rose" />
            {!staffOnly && (
              <Metric label="Month net profit" value={integerCurrency.format(dashboard.monthNetProfit ?? 0)} detail="gross profit minus expenses" tone={(dashboard.monthNetProfit ?? 0) >= 0 ? 'green' : 'rose'} />
            )}
            <Metric label="Receivables" value={integerCurrency.format(dashboard.receivablesTotal ?? 0)} detail={`${integerCurrency.format(dashboard.receivablesOverdue ?? 0)} overdue`} tone="amber" />
            <Metric label="Payables" value={integerCurrency.format(dashboard.payablesTotal ?? 0)} detail={`${integerCurrency.format(dashboard.payablesOverdue ?? 0)} overdue`} tone="rose" />
            <Metric label="Pending orders" value={dashboard.pendingOrdersCount.toLocaleString('en-IN')} detail={`${integerCurrency.format(dashboard.pendingOrdersValue)} awaiting receipt`} tone="amber" />
            <Metric label="Low stock alerts" value={dashboard.lowStockCount.toLocaleString('en-IN')} detail={`of ${dashboard.totalProducts} products`} tone="rose" />
            {!staffOnly && (
              <Metric label="Inventory value" value={integerCurrency.format(dashboard.stockValue)} detail="based on available stock" tone="blue" />
            )}
            <Metric label="Cash wallet" value={integerCurrency.format(dashboard.walletCashBalance)} detail={`${integerCurrency.format(dashboard.walletPendingCredit)} pending credit`} tone="green" />
          </section>

          {dashboard.periodComparison && (
            <section className="panel admin-panel" style={{ marginTop: '16px' }} aria-label="Period comparison">
              <div className="panel-heading" style={{ marginBottom: '12px' }}>
                <div><span className="eyebrow">PERIOD COMPARISON</span><h2>{dashboard.periodComparison.periodLabel} vs {dashboard.periodComparison.previousPeriodLabel}</h2></div>
              </div>
              <div className="kpi-strip">
                {[
                  { label: 'Sales', curr: dashboard.periodComparison.salesTotal, prev: dashboard.periodComparison.previousSalesTotal },
                  ...(!staffOnly ? [{ label: 'Gross profit', curr: dashboard.periodComparison.grossProfit, prev: dashboard.periodComparison.previousGrossProfit }] : []),
                  { label: 'Expenses', curr: dashboard.periodComparison.expensesTotal, prev: dashboard.periodComparison.previousExpensesTotal },
                  ...(!staffOnly ? [{ label: 'Net profit', curr: dashboard.periodComparison.netProfit, prev: dashboard.periodComparison.previousNetProfit }] : []),
                ].map((item) => {
                  const delta = formatDelta(item.curr, item.prev)
                  return (
                    <div key={item.label} className="kpi-box">
                      <span>{item.label}</span>
                      <strong>{integerCurrency.format(item.curr)}</strong>
                      <small className={`delta-label delta-${delta.tone}`}>{delta.text}</small>
                    </div>
                  )
                })}
              </div>
            </section>
          )}

          <section className="trend-grid" aria-label="Monthly trends">
            <TrendChart
              title="Sales"
              points={dashboard.salesMonthlyTrend}
              emptyMessage="No sales recorded in the last 6 months."
              emptyActionLabel={session.modules.includes('Sales') ? 'Record a sale' : undefined}
              onEmptyAction={session.modules.includes('Sales') ? () => onNavigate('/sales') : undefined}
            />
            <TrendChart
              title="Purchases"
              points={dashboard.purchasesMonthlyTrend}
              emptyMessage="No purchases recorded in the last 6 months."
              emptyActionLabel={session.modules.includes('PurchaseOrders') ? 'Create purchase order' : undefined}
              onEmptyAction={session.modules.includes('PurchaseOrders') ? () => onNavigate('/purchase-orders') : undefined}
            />
          </section>

          <section className="panel admin-panel" style={{ marginTop: '16px' }} aria-label="Recent transactions">
            <div className="panel-heading" style={{ marginBottom: '12px' }}>
              <div><span className="eyebrow">ACTIVITY</span><h2>Recent transactions</h2></div>
              <span className="panel-period">Last {(dashboard.recentTransactions ?? []).length} sales &amp; purchases</span>
            </div>
            {(dashboard.recentTransactions ?? []).length === 0 ? (
              <div className="chart-empty-state" style={{ minHeight: '110px' }}>
                <p className="empty-state" style={{ margin: 0 }}>No sales or purchases recorded yet.</p>
                {session.modules.includes('Sales') && (
                  <button className="secondary-button" type="button" onClick={() => onNavigate('/sales')}>Record a sale</button>
                )}
              </div>
            ) : (
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead><tr><th>Type</th><th>Reference</th><th>Customer / Supplier</th><th>Date</th><th>Amount</th><th>Status</th><th /></tr></thead>
                  <tbody>
                    {(dashboard.recentTransactions ?? []).map((tx, idx) => (
                      <tr key={`${tx.type}-${tx.reference}-${idx}`}>
                        <td><span className={`badge ${tx.type === 'Sale' ? 'info' : 'warn'}`}>{tx.type}</span></td>
                        <td><strong>{tx.reference}</strong></td>
                        <td>{tx.party || '—'}</td>
                        <td>{formatDate(tx.date)}</td>
                        <td><strong>{currency.format(tx.amount)}</strong></td>
                        <td><span className="badge">{tx.status}</span></td>
                        <td><button className="text-button" type="button" onClick={() => onNavigate(tx.href)}>View →</button></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          <section className="insight-grid">
            <section className="panel insight-panel">
              <div className="panel-heading"><div><span className="eyebrow">INVENTORY</span><h2>Available stock by category</h2></div></div>
              {dashboard.categoryDistribution.length === 0
                ? <p className="empty-state">No available stock by category yet.</p>
                : <div className="category-list">
                  {dashboard.categoryDistribution.map((category, index) => (
                    <div className="category-row" key={category.name}>
                      <div className={`category-swatch swatch-${index % 6}`} />
                      <span className="category-name">{category.name}</span>
                      <strong>{category.quantity.toLocaleString('en-IN')}</strong>
                      <div className="category-bar"><span style={{ width: `${Math.min(100, category.percentage)}%` }} /></div>
                    </div>
                  ))}
                </div>}
            </section>

            <section className="panel insight-panel">
              <div className="panel-heading"><div><span className="eyebrow">PERFORMANCE</span><h2>Category sales</h2></div></div>
              {dashboard.categorySales.length === 0
                ? <p className="empty-state">Record sales to see category performance.</p>
                : <div className="sales-category-list">
                  {dashboard.categorySales.slice(0, 8).map((category, index) => {
                    const maxQuantity = Math.max(1, ...dashboard.categorySales.map((item) => item.quantitySold))
                    return (
                      <div className="sales-category-row" key={category.name}>
                        <span>{category.name}</span>
                        <div className="sales-bar"><span style={{ width: `${category.quantitySold * 100 / maxQuantity}%` }} /></div>
                        <strong>{category.quantitySold.toLocaleString('en-IN')}</strong>
                        <span className="rank">{String(index + 1).padStart(2, '0')}</span>
                      </div>
                    )
                  })}
                </div>}
            </section>
          </section>

          <section className="insight-grid">
            <section className="panel insight-panel">
              <div className="panel-heading"><div><span className="eyebrow">COLLECTIONS</span><h2>Payment split</h2></div><span className="panel-period">{dashboard.periodComparison?.periodLabel ?? 'This month'}</span></div>
              {!(dashboard.paymentSplit ?? []).some((p) => p.amount > 0) ? (
                <p className="empty-state">No sales payments recorded in this period.</p>
              ) : (
                <div className="category-list">
                  {(dashboard.paymentSplit ?? []).map((p, idx) => (
                    <div className="category-row" key={p.method}>
                      <div className={`category-swatch swatch-${idx % 6}`} />
                      <span className="category-name">{p.method} ({p.count})</span>
                      <strong>{integerCurrency.format(p.amount)} · {p.percentage}%</strong>
                      <div className="category-bar"><span style={{ width: `${Math.min(100, p.percentage)}%` }} /></div>
                    </div>
                  ))}
                </div>
              )}
            </section>

            <section className="panel insight-panel">
              <div className="panel-heading"><div><span className="eyebrow">PRODUCTS</span><h2>Top-selling &amp; slow-moving</h2></div><span className="panel-period">{dashboard.periodComparison?.periodLabel ?? 'This month'}</span></div>
              <div className="product-insights-split">
                <div>
                  <strong className="insights-subheading">Top selling</strong>
                  {(dashboard.topSellingProducts ?? []).length === 0 ? (
                    <p className="empty-state" style={{ marginTop: '8px' }}>No product sales in this period.</p>
                  ) : (
                    <ul className="insight-mini-list">
                      {(dashboard.topSellingProducts ?? []).map((p) => (
                        <li key={`top-${p.name}`}><span>{p.name}</span><strong>{p.quantitySold} sold · {integerCurrency.format(p.revenue)}</strong></li>
                      ))}
                    </ul>
                  )}
                </div>
                <div>
                  <strong className="insights-subheading">Slow moving (in stock)</strong>
                  {(dashboard.slowMovingProducts ?? []).length === 0 ? (
                    <p className="empty-state" style={{ marginTop: '8px' }}>No in-stock items found.</p>
                  ) : (
                    <ul className="insight-mini-list">
                      {(dashboard.slowMovingProducts ?? []).map((p) => (
                        <li key={`slow-${p.name}`}><span>{p.name}</span><strong>{p.quantitySold} sold · {p.stockRemaining} left</strong></li>
                      ))}
                    </ul>
                  )}
                </div>
              </div>
            </section>
          </section>
        </>
      )}
    </AdminModuleShell>
  )
}

export function CategoriesScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [categories, setCategories] = useState<AdminCategoryList | null>(null)
  const [lookups, setLookups] = useState<AdminCategoryLookups | null>(null)
  const [searchText, setSearchText] = useState('')
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [refreshKey, setRefreshKey] = useState(0)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [subcategoryCount, setSubcategoryCount] = useState(0)
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [productTypeId, setProductTypeId] = useState('')
  const [parentCategoryId, setParentCategoryId] = useState('')
  const [isActive, setIsActive] = useState(true)
  const [imageUrl, setImageUrl] = useState('')
  const [imageFile, setImageFile] = useState<File | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    const query = new URLSearchParams({ page: String(page), pageSize: '100' })
    if (search) query.set('search', search)
    apiRequest<AdminCategoryList>(`/api/admin/categories?${query}`, { signal: controller.signal })
      .then(setCategories)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'Categories could not be loaded.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [page, refreshKey, search])

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<AdminCategoryLookups>('/api/admin/categories/lookups', { signal: controller.signal })
      .then(setLookups)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'Category options could not be loaded.')
      })
    return () => controller.abort()
  }, [])

  function resetForm() {
    setEditingId(null); setSubcategoryCount(0); setName(''); setDescription('')
    setProductTypeId(''); setParentCategoryId(''); setIsActive(true); setImageUrl('')
    setImageFile(null); setError(null); setNotice(null)
  }

  function startEditing(category: AdminCategory) {
    setEditingId(category.id); setSubcategoryCount(category.subcategoryCount)
    setName(category.name); setDescription(category.description ?? '')
    setProductTypeId(String(category.productTypeId))
    setParentCategoryId(category.parentCategoryId === null ? '' : String(category.parentCategoryId))
    setIsActive(category.isActive); setImageUrl(category.imageUrl ?? '')
    setImageFile(null); setError(null); setNotice(null)
  }

  async function saveCategory(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!csrfToken) { setError('Anti-forgery token is unavailable. Refresh and sign in again.'); return }
    setSaving(true); setError(null); setNotice(null)
    const body = new FormData()
    body.set('Name', name); body.set('Description', description)
    body.set('ProductTypeId', productTypeId); body.set('ParentCategoryId', parentCategoryId)
    body.set('IsActive', String(isActive)); body.set('ImageUrl', imageUrl)
    if (imageFile) body.set('ImageFile', imageFile)
    try {
      await apiRequest<AdminCategory>(
        editingId === null ? '/api/admin/categories' : `/api/admin/categories/${editingId}`,
        { method: editingId === null ? 'POST' : 'PUT', body },
        csrfToken,
      )
      const msg = editingId === null ? 'Category created.' : 'Category updated.'
      resetForm(); setNotice(msg); setLoading(true); setRefreshKey((c) => c + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Category could not be saved.')
    } finally { setSaving(false) }
  }

  async function deleteCategory(category: AdminCategory) {
    if (!csrfToken) { setError('Anti-forgery token is unavailable. Refresh and sign in again.'); return }
    if (!window.confirm(`Delete “${category.name}”? This cannot be undone.`)) return
    setError(null); setNotice(null)
    try {
      await apiRequest<void>(`/api/admin/categories/${category.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Category deleted.'); setLoading(true); setRefreshKey((c) => c + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Category could not be deleted.')
    }
  }

  const categoriesToRender = categories?.items ?? []

  return (
    <AdminModuleShell
      activeModule="Categories"
      title="Categories"
      eyebrow="CATALOG MANAGEMENT"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={<span className="date-label">{categories?.totalCount ?? 0} categories</span>}
    >
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="category-admin-layout">
        <section className="panel category-table-panel">
          <div className="category-toolbar">
            <form className="category-search" onSubmit={(e) => { e.preventDefault(); setPage(1); setSearch(searchText.trim()); setLoading(true) }}>
              <input aria-label="Search categories" placeholder="Search categories" value={searchText} onChange={(e) => setSearchText(e.target.value)} />
              <button className="secondary-button" type="submit">Search</button>
            </form>
            <button className="primary-button category-create-button" type="button" onClick={resetForm}>New category</button>
          </div>
          {loading && <p className="empty-state" role="status">Loading categories…</p>}
          {!loading && categoriesToRender.length === 0 && <p className="empty-state">No categories found.</p>}
          {categoriesToRender.length > 0 && (
            <>
              <div className="category-admin-table-wrap">
                <table className="category-admin-table">
                  <thead><tr><th>Name</th><th>Product type</th><th>Products</th><th>Status</th><th aria-label="Actions" /></tr></thead>
                  <tbody>{categoriesToRender.map((category) => (
                    <tr key={category.id}>
                      <td><strong>{category.name}</strong>{category.parentCategoryName && <small>Subcategory of {category.parentCategoryName}</small>}</td>
                      <td>{category.productTypeName}</td>
                      <td>{category.productItemCount}</td>
                      <td><span className={category.isActive ? 'category-state active-state' : 'category-state'}>{category.isActive ? 'Active' : 'Inactive'}</span></td>
                      <td className="category-row-actions">
                        <button className="text-button" type="button" onClick={() => startEditing(category)}>Edit</button>
                        <button className="text-button danger-text" type="button" onClick={() => void deleteCategory(category)}>Delete</button>
                      </td>
                    </tr>
                  ))}</tbody>
                </table>
              </div>
              {categories && categories.totalPages > 1 && (
                <nav className="category-pagination" aria-label="Category pages">
                  <button className="secondary-button" type="button" disabled={page <= 1} onClick={() => { setPage((c) => c - 1); setLoading(true) }}>Previous</button>
                  <span>Page {page} of {categories.totalPages}</span>
                  <button className="secondary-button" type="button" disabled={page >= categories.totalPages} onClick={() => { setPage((c) => c + 1); setLoading(true) }}>Next</button>
                </nav>
              )}
            </>
          )}
        </section>
        <form className="panel category-editor" onSubmit={(e) => void saveCategory(e)}>
          <div className="panel-heading"><div><span className="eyebrow">{editingId === null ? 'NEW ENTRY' : `EDITING #${editingId}`}</span><h2>{editingId === null ? 'Create category' : 'Edit category'}</h2></div></div>
          <label>Category name<input required maxLength={150} value={name} onChange={(e) => setName(e.target.value)} /></label>
          <label>Description<textarea maxLength={500} rows={3} value={description} onChange={(e) => setDescription(e.target.value)} /></label>
          <label>Product type<select required value={productTypeId} onChange={(e) => setProductTypeId(e.target.value)}><option value="">Select product type</option>{lookups?.productTypes.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></label>
          <label>Parent category<select disabled={subcategoryCount > 0} value={parentCategoryId} onChange={(e) => setParentCategoryId(e.target.value)}><option value="">Top-level category</option>{lookups?.parentCategories.filter((p) => p.id !== editingId && (!p.productTypeId || p.productTypeId === Number(productTypeId))).map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}</select></label>
          <label className="admin-check-label"><input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} /> Active in storefront</label>
          {imageUrl && <img className="category-image-preview" src={imageUrl} alt="Current category tile" />}
          <label>Tile image<input type="file" accept="image/*" onChange={(e) => setImageFile(e.target.files?.[0] ?? null)} /></label>
          <div className="category-editor-actions">
            <button className="primary-button" type="submit" disabled={saving || !lookups}>{saving ? 'Saving…' : editingId === null ? 'Create category' : 'Save changes'}</button>
            {editingId !== null && <button className="secondary-button" type="button" onClick={resetForm}>Cancel</button>}
          </div>
        </form>
      </div>
    </AdminModuleShell>
  )
}

export function ReviewsScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [reviews, setReviews] = useState<AdminReviewPage | null>(null)
  const [filter, setFilter] = useState('pending')
  const [refreshKey, setRefreshKey] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const controller = new AbortController()
    const query = new URLSearchParams({ pageSize: '100' })
    if (filter !== 'all') query.set('isApproved', String(filter === 'approved'))
    apiRequest<AdminReviewPage>(`/api/admin/reviews?${query}`, { signal: controller.signal })
      .then(setReviews)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Reviews could not be loaded.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [filter, refreshKey])

  async function reviewAction(id: number, action: 'approve' | 'featured' | 'delete', featured?: boolean) {
    if (!csrfToken) { setError('Anti-forgery token is unavailable. Refresh and sign in again.'); return }
    if (action === 'delete' && !window.confirm('Delete this customer review?')) return
    const path = action === 'featured' ? `/api/admin/reviews/${id}/featured` : `/api/admin/reviews/${id}${action === 'approve' ? '/approve' : ''}`
    const method = action === 'approve' ? 'POST' : action === 'featured' ? 'PUT' : 'DELETE'
    try {
      await apiRequest<void>(path, { method, ...(action === 'featured' ? { body: JSON.stringify({ isFeatured: featured }) } : {}) }, csrfToken)
      setError(null)
      setNotice(action === 'approve' ? 'Review approved.' : action === 'featured' ? 'Review featuring updated.' : 'Review deleted.')
      setLoading(true); setRefreshKey((c) => c + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'The review action failed.')
    }
  }

  return (
    <AdminModuleShell activeModule="Reviews" title="Product reviews" eyebrow="CUSTOMER VOICE" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <section className="panel operations-panel">
        <div className="operations-toolbar">
          <div><span className="eyebrow">MODERATION QUEUE</span><h2>{reviews?.totalCount ?? 0} reviews</h2></div>
          <label>Show<select value={filter} onChange={(e) => { setFilter(e.target.value); setLoading(true) }}><option value="pending">Pending</option><option value="approved">Approved</option><option value="all">All reviews</option></select></label>
        </div>
        {loading && <p className="empty-state" role="status">Loading reviews…</p>}
        {!loading && reviews?.items.length === 0 && <p className="empty-state">No reviews in this view.</p>}
        <div className="review-admin-list">
          {reviews?.items.map((review) => (
            <article className="review-admin-card" key={review.id}>
              <div className="review-admin-heading"><div><strong>{review.customerName}</strong><span>{review.productName}</span></div><span className={review.isApproved ? 'category-state active-state' : 'category-state'}>{review.isApproved ? 'Approved' : 'Pending'}</span></div>
              <div className="review-admin-stars" aria-label={`${review.rating} out of 5 stars`}>{'★'.repeat(review.rating)}</div>
              <p>{review.comment}</p>
              <div className="review-admin-actions">
                {!review.isApproved && <button className="secondary-button" type="button" onClick={() => void reviewAction(review.id, 'approve')}>Approve</button>}
                {review.isApproved && <button className="secondary-button" type="button" onClick={() => void reviewAction(review.id, 'featured', !review.isFeatured)}>{review.isFeatured ? 'Remove from home' : 'Feature on home'}</button>}
                <button className="text-button danger-text" type="button" onClick={() => void reviewAction(review.id, 'delete')}>Delete</button>
              </div>
            </article>
          ))}
        </div>
      </section>
    </AdminModuleShell>
  )
}

export function StockAlertsScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [groups, setGroups] = useState<AdminStockAlertGroup[]>([])
  const [refreshKey, setRefreshKey] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<AdminStockAlertGroup[]>('/api/admin/stock-alerts', { signal: controller.signal })
      .then(setGroups)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Stock alerts could not be loaded.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  async function markNotified(productItemId: number) {
    if (!csrfToken) { setError('Anti-forgery token is unavailable. Refresh and sign in again.'); return }
    try {
      await apiRequest<void>(`/api/admin/stock-alerts/products/${productItemId}/mark-notified`, { method: 'POST' }, csrfToken)
      setError(null); setNotice('All pending requests for this product were marked notified.')
      setLoading(true); setRefreshKey((c) => c + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Stock alerts could not be updated.')
    }
  }

  return (
    <AdminModuleShell activeModule="StockAlerts" title="Stock alerts" eyebrow="RESTOCK FOLLOW-UP" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      {loading && <p className="notice" role="status">Loading pending requests…</p>}
      {!loading && groups.length === 0 && <p className="notice">No customers are waiting for restocks.</p>}
      <div className="stock-alert-grid">
        {groups.map((group) => (
          <section className="panel stock-alert-card" key={group.productItemId}>
            <div className="panel-heading"><div><span className="eyebrow">{group.requests.length} WAITING</span><h2>{group.productName}</h2></div><a href={`/products/${group.productItemId}`} target="_blank" rel="noreferrer">View item ↗</a></div>
            <ul>{group.requests.map((r) => <li key={r.id}><a href={`https://wa.me/${encodeURIComponent(r.contactValue)}`} target="_blank" rel="noreferrer">{r.contactValue}</a><time>{new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium' }).format(new Date(r.createdAt))}</time></li>)}</ul>
            <button className="primary-button" type="button" onClick={() => void markNotified(group.productItemId)}>Mark all notified</button>
          </section>
        ))}
      </div>
    </AdminModuleShell>
  )
}

export function FeedbackPhotosScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [photos, setPhotos] = useState<AdminFeedbackPhoto[]>([])
  const [refreshKey, setRefreshKey] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<AdminFeedbackPhoto[]>('/api/admin/feedback-photos', { signal: controller.signal })
      .then(setPhotos)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Feedback photos could not be loaded.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  async function photoAction(photo: AdminFeedbackPhoto, action: 'featured' | 'delete') {
    if (!csrfToken) { setError('Anti-forgery token is unavailable. Refresh and sign in again.'); return }
    if (action === 'delete' && !window.confirm('Delete this customer photo?')) return
    try {
      await apiRequest<void>(
        action === 'featured' ? `/api/admin/feedback-photos/${photo.id}/featured` : `/api/admin/feedback-photos/${photo.id}`,
        action === 'featured' ? { method: 'PUT', body: JSON.stringify({ isFeatured: !photo.isFeatured }) } : { method: 'DELETE' },
        csrfToken,
      )
      setError(null); setNotice(action === 'featured' ? 'Photo featuring updated.' : 'Photo deleted.')
      setLoading(true); setRefreshKey((c) => c + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'The photo action failed.')
    }
  }

  return (
    <AdminModuleShell activeModule="FeedbackPhotos" title="Customer photos" eyebrow="STOREFRONT COMMUNITY" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      {loading && <p className="notice" role="status">Loading customer photos…</p>}
      {!loading && photos.length === 0 && <p className="notice">No customer photos have been submitted.</p>}
      <div className="feedback-admin-grid">
        {photos.map((photo) => (
          <article className="panel feedback-admin-card" key={photo.id}>
            <img src={photo.imageUrl} alt={photo.customerName ? `Shared by ${photo.customerName}` : 'Customer shared photo'} loading="lazy" />
            <div className="feedback-admin-info"><strong>{photo.customerName || 'A happy customer'}</strong><span>{photo.rating ? `${'★'.repeat(photo.rating)} · ` : ''}{new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium' }).format(new Date(photo.createdAt))}</span></div>
            <div className="feedback-admin-actions">
              <button className="secondary-button" type="button" onClick={() => void photoAction(photo, 'featured')}>{photo.isFeatured ? 'Remove feature' : 'Feature on store'}</button>
              <button className="text-button danger-text" type="button" onClick={() => void photoAction(photo, 'delete')}>Delete</button>
            </div>
          </article>
        ))}
      </div>
    </AdminModuleShell>
  )
}

export function ProductTypesScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [productTypes, setProductTypes] = useState<AdminProductType[]>([])
  const [editingId, setEditingId] = useState<number | null>(null)
  const [name, setName] = useState('')
  const [unit, setUnit] = useState('Piece')
  const [tracksStock, setTracksStock] = useState(true)
  const [allowsDecimalQuantity, setAllowsDecimalQuantity] = useState(false)
  const [isActive, setIsActive] = useState(true)
  const [attributes, setAttributes] = useState<AdminProductTypeAttribute[]>([])
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<AdminProductType[]>('/api/admin/product-types', { signal: controller.signal })
      .then(setProductTypes)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Product types could not be loaded.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  function resetForm() { setEditingId(null); setName(''); setUnit('Piece'); setTracksStock(true); setAllowsDecimalQuantity(false); setIsActive(true); setAttributes([]); setError(null); setNotice(null) }

  function editProductType(pt: AdminProductType) {
    setEditingId(pt.id); setName(pt.name); setUnit(pt.unit ?? 'Piece'); setTracksStock(pt.tracksStock ?? true); setAllowsDecimalQuantity(pt.allowsDecimalQuantity ?? false); setIsActive(pt.isActive)
    setAttributes(pt.attributes.map((a) => ({ ...a }))); setError(null); setNotice(null)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  async function saveProductType(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!csrfToken) { setError('Anti-forgery token is unavailable. Refresh and sign in again.'); return }
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest<AdminProductType>(
        editingId === null ? '/api/admin/product-types' : `/api/admin/product-types/${editingId}`,
        {
          method: editingId === null ? 'POST' : 'PUT',
          body: JSON.stringify({
            name,
            unit,
            tracksStock,
            allowsDecimalQuantity,
            isActive,
            attributes: attributes.map(({ id, name: attrName, dataType, isRequired, isVariant, defaultValue }) => ({
              id, name: attrName, dataType, isRequired, isVariant: Boolean(isVariant), defaultValue: defaultValue || null,
            })),
          }),
        },
        csrfToken,
      )
      const msg = editingId === null ? 'Product type created.' : 'Product type updated.'
      resetForm(); setNotice(msg); setLoading(true); setRefreshKey((c) => c + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Product type could not be saved.')
    } finally { setSaving(false) }
  }

  async function deleteProductType(pt: AdminProductType) {
    if (!csrfToken) { setError('Anti-forgery token is unavailable. Refresh and sign in again.'); return }
    if (!window.confirm(`Delete “${pt.name}”?`)) return
    try {
      await apiRequest<void>(`/api/admin/product-types/${pt.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Product type deleted.'); setLoading(true); setRefreshKey((c) => c + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Product type could not be deleted.')
    }
  }

  return (
    <AdminModuleShell activeModule="ProductTypes" title="Product types" eyebrow="PRODUCT CONFIGURATION" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="product-type-layout">
        <section className="panel product-type-list-panel">
          <div className="panel-heading"><div><span className="eyebrow">TYPE LIBRARY</span><h2>{productTypes.length} product types</h2></div><button className="secondary-button" type="button" onClick={resetForm}>New type</button></div>
          {loading && <p className="empty-state" role="status">Loading product types…</p>}
          {!loading && productTypes.length === 0 && <p className="empty-state">No product types have been created.</p>}
          <div className="product-type-list">
            {productTypes.map((pt) => (
              <article className={`product-type-row${editingId === pt.id ? ' selected' : ''}`} key={pt.id}>
                <div><strong>{pt.name}</strong><span>{pt.unit ?? 'Piece'}{pt.tracksStock === false ? ' · No stock' : ''}{pt.allowsDecimalQuantity ? ' · Decimal qty' : ''} · {pt.attributes.length} attributes · {pt.categoryCount} categories</span></div>
                <span className={pt.isActive ? 'category-state active-state' : 'category-state'}>{pt.isActive ? 'Active' : 'Inactive'}</span>
                <button className="text-button" type="button" onClick={() => editProductType(pt)}>Edit</button>
                <button className="text-button danger-text" type="button" onClick={() => void deleteProductType(pt)}>Delete</button>
              </article>
            ))}
          </div>
        </section>
        <form className="panel product-type-editor admin-form" onSubmit={(e) => void saveProductType(e)}>
          <div className="panel-heading"><div><span className="eyebrow">{editingId === null ? 'NEW ENTRY' : `EDITING #${editingId}`}</span><h2>{editingId === null ? 'Create product type' : 'Edit product type'}</h2></div></div>
          <label>Type name<input required maxLength={100} value={name} onChange={(e) => setName(e.target.value)} /></label>
          <label className="admin-check-label"><input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} /> Active</label>
          <details className="admin-stack" style={{ gap: '10px', padding: '10px 12px', border: '1px solid #e8ebef', borderRadius: '6px', background: '#fafbfd' }}>
            <summary style={{ cursor: 'pointer', color: '#536174', fontSize: '0.8125rem', fontWeight: 600 }}>
              Stock &amp; unit behavior ({unit}{!tracksStock ? ' · No stock' : ''}{allowsDecimalQuantity ? ' · Decimal qty' : ''})
            </summary>
            <label style={{ display: 'flex', flexDirection: 'column', gap: '6px', color: '#536174', fontSize: '0.8125rem', fontWeight: 600 }}>Unit
              <select value={unit} onChange={(e) => {
                const u = e.target.value
                setUnit(u)
                if (u === 'Service') { setTracksStock(false); setAllowsDecimalQuantity(false) }
                else if (u === 'Metre') { setTracksStock(true); setAllowsDecimalQuantity(true) }
                else { setTracksStock(true); setAllowsDecimalQuantity(false) }
              }}>
                <option value="Piece">Piece</option>
                <option value="Pair">Pair</option>
                <option value="Metre">Metre</option>
                <option value="Set">Set</option>
                <option value="Service">Service</option>
              </select>
            </label>
            <div className="admin-form-grid">
              <label className="admin-check-label"><input type="checkbox" checked={tracksStock} onChange={(e) => setTracksStock(e.target.checked)} /> Tracks stock</label>
              <label className="admin-check-label"><input type="checkbox" checked={allowsDecimalQuantity} onChange={(e) => setAllowsDecimalQuantity(e.target.checked)} /> Decimal qty</label>
            </div>
          </details>
          <div className="attribute-editor-heading"><strong>Product attributes</strong><button className="text-button" type="button" onClick={() => setAttributes((c) => [...c, { id: 0, name: '', dataType: 'Text', isRequired: false, isVariant: false, displayOrder: c.length, defaultValue: null }])}>+ Add attribute</button></div>
          {attributes.map((attr, idx) => (
            <fieldset className="attribute-editor-row" key={`${attr.id}-${idx}`}>
              <legend>Attribute {idx + 1}</legend>
              <label>Name<input required maxLength={100} value={attr.name} onChange={(e) => setAttributes((c) => c.map((it, i) => i === idx ? { ...it, name: e.target.value } : it))} /></label>
              <label>Data type<select value={attr.dataType} onChange={(e) => {
                const raw = e.target.value
                const dt: AdminProductTypeAttribute['dataType'] = raw === 'Number' ? 'Number' : raw === 'Date' ? 'Date' : raw === 'Dropdown' ? 'Dropdown' : 'Text'
                setAttributes((c) => c.map((it, i) => i === idx ? { ...it, dataType: dt } : it))
              }}><option value="Text">Text</option><option value="Number">Number</option><option value="Date">Date</option><option value="Dropdown">Dropdown</option></select></label>
              <label>{attr.dataType === 'Dropdown' ? 'Options (comma-separated)' : 'Default value'}
                <input
                  maxLength={200}
                  placeholder={attr.dataType === 'Dropdown' ? 'e.g. S, M, L, XL, XXL' : ''}
                  value={attr.defaultValue ?? ''}
                  onChange={(e) => setAttributes((c) => c.map((it, i) => i === idx ? { ...it, defaultValue: e.target.value || null } : it))}
                />
              </label>
              <div style={{ display: 'flex', gap: '12px', alignItems: 'center' }}>
                <label className="admin-check-label"><input type="checkbox" checked={attr.isRequired} onChange={(e) => setAttributes((c) => c.map((it, i) => i === idx ? { ...it, isRequired: e.target.checked } : it))} /> Required</label>
                <label className="admin-check-label"><input type="checkbox" checked={Boolean(attr.isVariant)} onChange={(e) => setAttributes((c) => c.map((it, i) => i === idx ? { ...it, isVariant: e.target.checked } : it))} /> Variant</label>
              </div>
              <button className="text-button danger-text" type="button" onClick={() => setAttributes((c) => c.filter((_, i) => i !== idx))}>Remove attribute</button>
            </fieldset>
          ))}
          <div className="category-editor-actions">
            <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : editingId === null ? 'Create product type' : 'Save changes'}</button>
            {editingId !== null && <button className="secondary-button" type="button" onClick={resetForm}>Cancel</button>}
          </div>
        </form>
      </div>
    </AdminModuleShell>
  )
}
