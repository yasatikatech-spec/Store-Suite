import { useEffect, useRef, useState, type FormEvent } from 'react'
import { ApiError, apiRequest, currency, formatDate, setTenantSlug } from '../api'

type SuperAdminSession = {
  email: string
  displayName: string
}

type BusinessTypeOption = {
  id: number
  code: string
  name: string
  isActive: boolean
}

type TenantSummary = {
  id: number
  name: string
  slug: string
  customDomain: string | null
  businessTypeId: number | null
  businessTypeName: string | null
  subscriptionPlanId: number | null
  planName: string
  subscriptionStatus: string
  subscriptionExpiresAt: string | null
  isActive: boolean
  databaseName: string
  createdAt: string
}

type SubscriptionPlan = {
  id: number
  code: string
  name: string
  description: string | null
  monthlyPrice: number
  isActive: boolean
  sortOrder: number
  enabledModules: string[]
}

type ModuleOption = {
  key: string
  displayName: string
}

const ONLINE_STORE_SUBMODULES = new Set(['Banners', 'Reviews', 'Combos', 'FeedbackPhotos', 'StockAlerts', 'Coupons'])
const REPORT_SUBMODULES = ['ReportStock', 'ReportSales', 'ReportPurchases', 'ReportProfitLoss', 'ReportCashFlow', 'ReportGst']
const REPORT_SUBMODULE_SET = new Set(REPORT_SUBMODULES)

export function SuperAdminScreen({
  onNavigate,
}: {
  onNavigate: (path: string) => void
}) {
  const [csrfToken, setCsrfToken] = useState<string | null>(null)
  const [session, setSession] = useState<SuperAdminSession | null>(null)
  const [ready, setReady] = useState(false)
  const [email, setEmail] = useState(() => localStorage.getItem('storesuite_superadmin_email') ?? '')
  const [password, setPassword] = useState('')
  const [loginError, setLoginError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const [tab, setTab] = useState<'companies' | 'create-company' | 'plans'>('companies')
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [tenants, setTenants] = useState<TenantSummary[]>([])
  const [businessTypes, setBusinessTypes] = useState<BusinessTypeOption[]>([])
  const [plans, setPlans] = useState<SubscriptionPlan[]>([])
  const [modules, setModules] = useState<ModuleOption[]>([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  // New company form
  const [companyName, setCompanyName] = useState('')
  const [slug, setSlug] = useState('')
  const [selectedBusinessTypeId, setSelectedBusinessTypeId] = useState<string>('')
  const [selectedPlanId, setSelectedPlanId] = useState<string>('')
  const [subscriptionStatus, setSubscriptionStatus] = useState('Active')
  const [subscriptionExpiresAt, setSubscriptionExpiresAt] = useState('')
  const [customDomain, setCustomDomain] = useState('')
  const [adminEmail, setAdminEmail] = useState('')
  const [adminPassword, setAdminPassword] = useState('')
  const [connectionString, setConnectionString] = useState('')
  const [creating, setCreating] = useState(false)

  // Edit company modal
  const [editingTenant, setEditingTenant] = useState<TenantSummary | null>(null)
  const [editName, setEditName] = useState('')
  const [editCustomDomain, setEditCustomDomain] = useState('')
  const [editIsActive, setEditIsActive] = useState(true)
  const [editPlanId, setEditPlanId] = useState<string>('')
  const [editSubStatus, setEditSubStatus] = useState('Active')
  const [editExpiresAt, setEditExpiresAt] = useState('')
  const [savingTenant, setSavingTenant] = useState(false)

  // Assign business type & seed modal
  const [assigningTenant, setAssigningTenant] = useState<TenantSummary | null>(null)
  const [assignBusinessTypeId, setAssignBusinessTypeId] = useState<string>('')
  const [assigningSaving, setAssigningSaving] = useState(false)

  // Plan editor
  const [editingPlanId, setEditingPlanId] = useState<number | null>(null)
  const [planCode, setPlanCode] = useState('')
  const [planName, setPlanName] = useState('')
  const [planDesc, setPlanDesc] = useState('')
  const [planPrice, setPlanPrice] = useState('0')
  const [planSort, setPlanSort] = useState('1')
  const [planActive, setPlanActive] = useState(true)
  const [planModules, setPlanModules] = useState<string[]>([])
  const [savingPlan, setSavingPlan] = useState(false)
  const planFormRef = useRef<HTMLFormElement>(null)
  const planNameInputRef = useRef<HTMLInputElement>(null)

  useEffect(() => {
    const controller = new AbortController()
    async function init() {
      try {
        const antiForgery = await apiRequest<{ requestToken: string }>('/api/superadmin/auth/antiforgery', {
          signal: controller.signal,
        })
        setCsrfToken(antiForgery.requestToken)
        try {
          const s = await apiRequest<SuperAdminSession>('/api/superadmin/auth/session', {
            signal: controller.signal,
          })
          setSession(s)
          setLoading(true)
        } catch (err: unknown) {
          if (err instanceof DOMException && err.name === 'AbortError') return
          if (!(err instanceof ApiError) || err.status !== 401) {
            setLoginError(err instanceof Error ? err.message : 'Unable to reach SuperAdmin API.')
          }
        }
      } catch (err: unknown) {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setLoginError(err instanceof Error ? err.message : 'Unable to reach SuperAdmin API.')
      } finally {
        if (!controller.signal.aborted) setReady(true)
      }
    }
    void init()
    return () => controller.abort()
  }, [])

  useEffect(() => {
    if (!session) return
    const controller = new AbortController()
    Promise.all([
      apiRequest<TenantSummary[]>('/api/superadmin/tenants', { signal: controller.signal }),
      apiRequest<{ plans: SubscriptionPlan[]; modules: ModuleOption[] }>('/api/superadmin/plans', { signal: controller.signal }),
      apiRequest<BusinessTypeOption[]>('/api/superadmin/business-types', { signal: controller.signal }),
    ])
      .then(([tenantList, planData, businessTypeList]) => {
        setTenants(tenantList)
        setPlans(planData.plans)
        setModules(planData.modules)
        setBusinessTypes(businessTypeList)
        if (!selectedPlanId && planData.plans[0]) {
          setSelectedPlanId(String(planData.plans[0].id))
        }
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load SuperAdmin data.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [session, refreshKey, selectedPlanId])

  useEffect(() => {
    if (!session || !tenants.some((t) => t.subscriptionStatus === 'Provisioning')) return
    const timer = window.setInterval(() => setRefreshKey((k) => k + 1), 4000)
    return () => window.clearInterval(timer)
  }, [session, tenants])

  async function login(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSubmitting(true); setLoginError(null)
    try {
      const signedIn = await apiRequest<SuperAdminSession>(
        '/api/superadmin/auth/login',
        { method: 'POST', body: JSON.stringify({ email, password, rememberMe: true }) },
        csrfToken,
      )
      localStorage.setItem('storesuite_superadmin_email', email.trim())
      setLoading(true)
      setSession(signedIn)
      setPassword('')
    } catch (err) {
      setLoginError(err instanceof Error ? err.message : 'SuperAdmin sign-in failed.')
    } finally { setSubmitting(false) }
  }

  async function logout() {
    if (!csrfToken) return
    await apiRequest<void>('/api/superadmin/auth/logout', { method: 'POST' }, csrfToken)
    setSession(null)
    setTenants([])
  }

  async function createCompany(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    if (!selectedBusinessTypeId) {
      setError('Please select a Business Type.')
      return
    }
    setCreating(true); setError(null); setNotice(null)
    const chosenPlan = plans.find((p) => String(p.id) === selectedPlanId)
    try {
      const created = await apiRequest<TenantSummary>(
        '/api/superadmin/tenants',
        {
          method: 'POST',
          body: JSON.stringify({
            name: companyName,
            slug,
            businessTypeId: Number(selectedBusinessTypeId),
            subscriptionPlanId: chosenPlan?.id ?? null,
            planName: chosenPlan?.name ?? 'Basic',
            subscriptionStatus,
            subscriptionExpiresAt: subscriptionExpiresAt ? new Date(subscriptionExpiresAt).toISOString() : null,
            customDomain: customDomain || null,
            adminEmail,
            adminPassword,
            connectionString: connectionString || null,
          }),
        },
        csrfToken,
      )
      setNotice(`Company "${created.name}" created. Provisioning database (DB: ${created.databaseName})…`)
      setCompanyName(''); setSlug(''); setSelectedBusinessTypeId(''); setCustomDomain(''); setAdminEmail(''); setAdminPassword(''); setConnectionString('')
      setSubscriptionExpiresAt('')
      setTab('companies')
      setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create company.')
    } finally { setCreating(false) }
  }

  function openAssignBusinessType(t: TenantSummary) {
    setAssigningTenant(t)
    setAssignBusinessTypeId(t.businessTypeId ? String(t.businessTypeId) : (businessTypes[0] ? String(businessTypes[0].id) : ''))
  }

  async function saveAssignBusinessType(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !assigningTenant || !assignBusinessTypeId) return
    setAssigningSaving(true); setError(null); setNotice(null)
    try {
      const res = await apiRequest<{
        tenant: TenantSummary
        seedResult: { productTypesAdded: number; attributesAdded: number; categoriesAdded: number }
      }>(
        `/api/superadmin/tenants/${assigningTenant.id}/business-type`,
        {
          method: 'POST',
          body: JSON.stringify({ businessTypeId: Number(assignBusinessTypeId) }),
        },
        csrfToken,
      )
      setNotice(
        `Assigned "${res.tenant.businessTypeName}" to ${res.tenant.name} (seeded ${res.seedResult.categoriesAdded} categories, ${res.seedResult.productTypesAdded} product types, ${res.seedResult.attributesAdded} attributes).`,
      )
      setAssigningTenant(null)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to assign business type.')
    } finally { setAssigningSaving(false) }
  }

  function openEditTenant(t: TenantSummary) {
    setEditingTenant(t)
    setEditName(t.name)
    setEditCustomDomain(t.customDomain ?? '')
    setEditIsActive(t.isActive)
    const matched = plans.find((p) => p.id === t.subscriptionPlanId || p.name === t.planName)
    setEditPlanId(matched ? String(matched.id) : '')
    setEditSubStatus(t.subscriptionStatus || 'Active')
    setEditExpiresAt(t.subscriptionExpiresAt ? t.subscriptionExpiresAt.slice(0, 10) : '')
  }

  async function deleteTenant(t: TenantSummary) {
    if (!csrfToken) return
    if (!window.confirm(`Delete company "${t.name}" (${t.slug}) from the platform?`)) return
    setError(null); setNotice(null)
    try {
      await apiRequest<void>(`/api/superadmin/tenants/${t.id}`, { method: 'DELETE' }, csrfToken)
      setNotice(`Company "${t.name}" deleted.`)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete company.')
    }
  }

  async function saveTenantSubscription(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !editingTenant) return
    setSavingTenant(true); setError(null); setNotice(null)
    const chosenPlan = plans.find((p) => String(p.id) === editPlanId)
    try {
      await apiRequest<TenantSummary>(
        `/api/superadmin/tenants/${editingTenant.id}`,
        {
          method: 'PUT',
          body: JSON.stringify({
            name: editName,
            subscriptionPlanId: chosenPlan?.id ?? null,
            planName: chosenPlan?.name ?? editingTenant.planName,
            subscriptionStatus: editSubStatus,
            subscriptionExpiresAt: editExpiresAt ? new Date(editExpiresAt).toISOString() : null,
            customDomain: editCustomDomain || null,
            isActive: editIsActive,
          }),
        },
        csrfToken,
      )
      setNotice(`Updated "${editName}".`)
      setEditingTenant(null)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update company.')
    } finally { setSavingTenant(false) }
  }

  function focusPlanForm() {
    planFormRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' })
    planNameInputRef.current?.focus({ preventScroll: true })
  }

  function resetPlanForm(shouldFocus = false) {
    setEditingPlanId(null); setPlanCode(''); setPlanName(''); setPlanDesc('')
    setPlanPrice('0'); setPlanSort(String(plans.length + 1)); setPlanActive(true)
    setPlanModules([])
    if (shouldFocus) focusPlanForm()
  }

  function startEditPlan(p: SubscriptionPlan) {
    setEditingPlanId(p.id); setPlanCode(p.code); setPlanName(p.name)
    setPlanDesc(p.description ?? ''); setPlanPrice(String(p.monthlyPrice))
    setPlanSort(String(p.sortOrder)); setPlanActive(p.isActive)
    setPlanModules([...p.enabledModules])
    setError(null); setNotice(null)
    focusPlanForm()
  }

  async function savePlan(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSavingPlan(true); setError(null); setNotice(null)
    try {
      await apiRequest<SubscriptionPlan>(
        editingPlanId === null ? '/api/superadmin/plans' : `/api/superadmin/plans/${editingPlanId}`,
        {
          method: editingPlanId === null ? 'POST' : 'PUT',
          body: JSON.stringify({
            code: planCode || planName,
            name: planName,
            description: planDesc || null,
            monthlyPrice: Number(planPrice) || 0,
            isActive: planActive,
            sortOrder: Number(planSort) || 0,
            enabledModules: planModules,
          }),
        },
        csrfToken,
      )
      setNotice(editingPlanId === null ? 'Subscription plan created.' : 'Subscription plan updated.')
      resetPlanForm(); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save plan.')
    } finally { setSavingPlan(false) }
  }

  if (!ready) {
    return <main className="splash-state"><span className="spinner" />Loading SuperAdmin console…</main>
  }

  if (!session) {
    return (
      <main className="login-shell">
        <section className="login-card">
          <div className="login-brand">
            <span className="brand-mark">S</span>
            <span>store_suite <small>SUPERADMIN</small></span>
          </div>
          <div className="eyebrow">PLATFORM CONTROL PLANE</div>
          <h1>SuperAdmin sign in</h1>
          <p className="login-intro">Manage SaaS companies, subscription plans, and isolated tenant databases.</p>
          {loginError && <p className="notice error-notice" role="alert">{loginError}</p>}
          <form className="login-form" method="post" onSubmit={(e) => void login(e)}>
            <label>Email<input name="email" type="email" autoComplete="username" required autoFocus value={email} onChange={(e) => setEmail(e.target.value)} /></label>
            <label>Password<input name="password" type="password" autoComplete="current-password" required value={password} onChange={(e) => setPassword(e.target.value)} /></label>
            <button className="primary-button" type="submit" disabled={submitting || !csrfToken}>
              {submitting ? 'Signing in…' : 'Sign in as SuperAdmin'}
            </button>
          </form>
          <p className="login-footnote">
            <button className="text-button" type="button" onClick={() => onNavigate('/')}>← Back to Company Admin Login</button>
          </p>
        </section>
      </main>
    )
  }

  return (
    <div className="admin-shell">
      <div className="mobile-nav-bar">
        <div className="admin-brand">
          <span className="brand-mark">S</span>
          <span>store_suite<small>SUPERADMIN</small></span>
        </div>
        <button
          className="secondary-button"
          type="button"
          aria-expanded={mobileNavOpen}
          onClick={() => setMobileNavOpen((open) => !open)}
        >
          {mobileNavOpen ? 'Close ✕' : '☰ Menu'}
        </button>
      </div>
      {mobileNavOpen && <div className="mobile-nav-backdrop" onClick={() => setMobileNavOpen(false)} />}
      <aside className={`sidebar${mobileNavOpen ? ' open' : ''}`}>
        <div className="admin-brand">
          <span className="brand-mark">S</span>
          <span>store_suite<small>SUPERADMIN</small></span>
        </div>
        <div className="sidebar-caption">PLATFORM</div>
        <button type="button" className={`sidebar-link${tab === 'companies' ? ' active' : ''}`} style={{ border: 0, background: tab === 'companies' ? '#eef2f8' : 'transparent', textAlign: 'left', cursor: 'pointer' }} onClick={() => { setTab('companies'); setMobileNavOpen(false) }}>
          <span className="nav-icon">◈</span><span className="nav-label">Created companies</span>
        </button>
        <button type="button" className={`sidebar-link${tab === 'create-company' ? ' active' : ''}`} style={{ border: 0, background: tab === 'create-company' ? '#eef2f8' : 'transparent', textAlign: 'left', cursor: 'pointer' }} onClick={() => { setTab('create-company'); setMobileNavOpen(false) }}>
          <span className="nav-icon">＋</span><span className="nav-label">Create new company</span>
        </button>
        <button type="button" className={`sidebar-link${tab === 'plans' ? ' active' : ''}`} style={{ border: 0, background: tab === 'plans' ? '#eef2f8' : 'transparent', textAlign: 'left', cursor: 'pointer' }} onClick={() => { setTab('plans'); setMobileNavOpen(false) }}>
          <span className="nav-icon">❖</span><span className="nav-label">Subscription plans</span>
        </button>
        <div className="sidebar-bottom">
          <div className="user-avatar">SA</div>
          <div className="user-info"><strong>{session.displayName}</strong><span>{session.email}</span></div>
          <button className="signout-button" type="button" aria-label="Sign out" onClick={() => void logout()}>↪</button>
        </div>
      </aside>
      <main className="admin-content admin-module-content">
        <header className="topbar">
          <div>
            <span className="eyebrow">MULTI-TENANT SAAS</span>
            <h1>
              {tab === 'companies'
                ? 'Created companies & subscriptions'
                : tab === 'create-company'
                  ? 'Create new company'
                  : 'Subscription plans & menus'}
            </h1>
          </div>
          <div className="topbar-actions">
            <button className="secondary-button" type="button" onClick={() => onNavigate('/')}>Company Admin ↗</button>
          </div>
        </header>

        {!(assigningTenant || editingTenant) && error && <p className="notice error-notice" role="alert">{error}</p>}
        {notice && <p className="notice success-notice" role="status">{notice}</p>}

        {tab === 'companies' ? (
          <section className="panel admin-panel">
            <div className="admin-toolbar">
              <h2>Registered companies ({tenants.length})</h2>
              <button className="secondary-button" type="button" onClick={() => setTab('create-company')}>+ Create new company</button>
            </div>
            {loading ? <p className="empty-state">Loading companies…</p> : tenants.length === 0 ? <p className="empty-state">No companies provisioned yet.</p> : (
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead><tr><th>Company</th><th>Business type</th><th>Database</th><th>Plan</th><th>Subscription</th><th /></tr></thead>
                  <tbody>
                    {tenants.map((t) => (
                      <tr key={t.id}>
                        <td><strong>{t.name}</strong><small>{t.slug}{t.customDomain ? ` · ${t.customDomain}` : ''}</small></td>
                        <td><span className="badge">{t.businessTypeName ?? 'Not assigned'}</span></td>
                        <td><code>{t.databaseName}</code></td>
                        <td><span className="badge info">{t.planName}</span></td>
                        <td>
                          <span className={`badge ${t.subscriptionStatus === 'Active' && t.isActive ? 'success' : t.subscriptionStatus === 'Trial' || t.subscriptionStatus === 'Provisioning' ? 'warn' : 'danger'}`}>
                            {t.isActive ? t.subscriptionStatus : 'Suspended'}
                          </span>
                          {t.subscriptionExpiresAt && <small>Exp: {formatDate(t.subscriptionExpiresAt)}</small>}
                        </td>
                        <td className="row-actions">
                          <button className="text-button" type="button" onClick={() => { setTenantSlug(t.slug); onNavigate('/') }}>Open Admin</button>
                          <button className="text-button" type="button" onClick={() => openAssignBusinessType(t)}>Business Type</button>
                          <button className="text-button" type="button" onClick={() => openEditTenant(t)}>Edit</button>
                          <button className="text-button danger-text" type="button" onClick={() => void deleteTenant(t)}>Delete</button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        ) : tab === 'create-company' ? (
          <form className="panel admin-panel admin-form" style={{ maxWidth: '720px' }} onSubmit={(e) => void createCompany(e)}>
            <div className="panel-heading"><div><span className="eyebrow">PROVISION TENANT</span><h2>Add new company</h2></div></div>
              <label>
                Company name
                <input
                  required
                  placeholder="Acme Retail Pvt Ltd"
                  value={companyName}
                  onChange={(e) => {
                    const val = e.target.value
                    setCompanyName(val)
                    if (!slug || slug === companyName.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')) {
                      setSlug(val.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, ''))
                    }
                  }}
                />
              </label>
              <div className="admin-form-grid">
                <label>Slug (subdomain)<input required pattern="[a-z0-9][a-z0-9-]{1,48}[a-z0-9]" placeholder="acme-retail" value={slug} onChange={(e) => setSlug(e.target.value.toLowerCase())} /></label>
                <label>Business Type
                  <select required value={selectedBusinessTypeId} onChange={(e) => setSelectedBusinessTypeId(e.target.value)}>
                    <option value="">Select business type…</option>
                    {businessTypes.map((bt) => (
                      <option key={bt.id} value={bt.id}>{bt.name}</option>
                    ))}
                  </select>
                </label>
                <label>Subscription plan
                  <select required value={selectedPlanId} onChange={(e) => setSelectedPlanId(e.target.value)}>
                    {plans.filter((p) => p.isActive).map((p) => (
                      <option key={p.id} value={p.id}>
                        {p.name} ({currency.format(p.monthlyPrice)}/mo · {p.enabledModules.length} menus)
                      </option>
                    ))}
                  </select>
                </label>
                <label>Status
                  <select value={subscriptionStatus} onChange={(e) => setSubscriptionStatus(e.target.value)}>
                    <option value="Active">Active</option>
                    <option value="Trial">Trial</option>
                  </select>
                </label>
                <label>Expires on (optional)<input type="date" value={subscriptionExpiresAt} onChange={(e) => setSubscriptionExpiresAt(e.target.value)} /></label>
              </div>
              <label>Custom domain (optional)<input placeholder="shop.acmeretail.com" value={customDomain} onChange={(e) => setCustomDomain(e.target.value)} /></label>
              <div className="admin-form-grid">
                <label>Initial admin email<input type="email" required placeholder="admin@acmeretail.com" value={adminEmail} onChange={(e) => setAdminEmail(e.target.value)} /></label>
                <label>Initial admin password<input type="password" required minLength={6} value={adminPassword} onChange={(e) => setAdminPassword(e.target.value)} /></label>
              </div>
              <label>Custom DB connection string (optional)<input placeholder="Leave blank to auto-create PostgreSQL DB" value={connectionString} onChange={(e) => setConnectionString(e.target.value)} /></label>
              <button className="primary-button" type="submit" disabled={creating}>
                {creating ? 'Provisioning database…' : 'Create company & database'}
              </button>
            </form>
        ) : (
          <div className="admin-two-col">
            <section className="panel admin-panel">
              <div className="admin-toolbar">
                <h2>Plans ({plans.length})</h2>
                <button className="secondary-button" type="button" onClick={() => resetPlanForm(true)}>+ New plan</button>
              </div>
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead><tr><th>Plan</th><th>Price / mo</th><th>Enabled menus</th><th>Status</th><th /></tr></thead>
                  <tbody>
                    {plans.map((p) => (
                      <tr key={p.id}>
                        <td><strong>{p.name}</strong>{p.description && <small>{p.description}</small>}</td>
                        <td>{currency.format(p.monthlyPrice)}</td>
                        <td>{p.enabledModules.length} / {modules.length}</td>
                        <td><span className={`badge ${p.isActive ? 'success' : ''}`}>{p.isActive ? 'Active' : 'Inactive'}</span></td>
                        <td><button className="text-button" type="button" onClick={() => startEditPlan(p)}>Edit</button></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </section>

            <form ref={planFormRef} className="panel admin-panel admin-form" onSubmit={(e) => void savePlan(e)}>
              <div className="panel-heading">
                <div><span className="eyebrow">{editingPlanId === null ? 'NEW PLAN' : `EDITING ${planCode.toUpperCase()}`}</span><h2>{editingPlanId === null ? 'Create plan' : `Edit ${planName}`}</h2></div>
              </div>
              <div className="admin-form-grid">
                <label>Plan name<input ref={planNameInputRef} required value={planName} onChange={(e) => setPlanName(e.target.value)} /></label>
                <label>Monthly price (₹)<input type="number" step="0.01" min="0" required value={planPrice} onChange={(e) => setPlanPrice(e.target.value)} /></label>
              </div>
              <label>Description<textarea rows={2} value={planDesc} onChange={(e) => setPlanDesc(e.target.value)} /></label>
              <div className="admin-form-grid">
                <label>Sort order<input type="number" value={planSort} onChange={(e) => setPlanSort(e.target.value)} /></label>
                <label className="admin-check-label" style={{ alignSelf: 'end', paddingBottom: '8px' }}>
                  <input type="checkbox" checked={planActive} onChange={(e) => setPlanActive(e.target.checked)} /> Plan active
                </label>
              </div>
              <div className="attribute-editor-heading">
                <strong>Enabled menus & features ({planModules.length})</strong>
                <div className="row-actions">
                  <button className="text-button" type="button" onClick={() => setPlanModules(modules.map((m) => m.key))}>Select all</button>
                  <button className="text-button" type="button" onClick={() => setPlanModules([])}>Clear</button>
                </div>
              </div>
              <div className="admin-form-grid" style={{ gap: '8px' }}>
                {modules.map((mod) => {
                  const checked = planModules.includes(mod.key)
                  return (
                    <label key={mod.key} className="admin-check-label">
                      <input
                        type="checkbox"
                        checked={checked}
                        onChange={(e) => {
                          const isChecked = e.target.checked
                          setPlanModules((curr) => {
                            if (mod.key === 'OnlineStore') {
                              return isChecked
                                ? Array.from(new Set([...curr, 'OnlineStore', ...ONLINE_STORE_SUBMODULES]))
                                : curr.filter((k) => k !== 'OnlineStore' && !ONLINE_STORE_SUBMODULES.has(k))
                            }
                            if (mod.key === 'Reports') {
                              return isChecked
                                ? Array.from(new Set([...curr, 'Reports', ...REPORT_SUBMODULES]))
                                : curr.filter((k) => k !== 'Reports' && !REPORT_SUBMODULE_SET.has(k))
                            }
                            if (isChecked) {
                              if (ONLINE_STORE_SUBMODULES.has(mod.key)) {
                                return Array.from(new Set([...curr, 'OnlineStore', mod.key]))
                              }
                              if (REPORT_SUBMODULE_SET.has(mod.key)) {
                                return Array.from(new Set([...curr, 'Reports', mod.key]))
                              }
                              return [...curr, mod.key]
                            }
                            const next = curr.filter((k) => k !== mod.key)
                            if (REPORT_SUBMODULE_SET.has(mod.key) && !next.some((k) => REPORT_SUBMODULE_SET.has(k))) {
                              return next.filter((k) => k !== 'Reports')
                            }
                            return next
                          })
                        }}
                      />
                      {mod.displayName}
                    </label>
                  )
                })}
              </div>
              <div className="category-editor-actions">
                <button className="primary-button" type="submit" disabled={savingPlan}>{savingPlan ? 'Saving…' : 'Save plan'}</button>
                {editingPlanId !== null && <button className="secondary-button" type="button" onClick={() => resetPlanForm()}>Cancel</button>}
              </div>
            </form>
          </div>
        )}

        {assigningTenant && (
          <div className="modal-backdrop" role="dialog" aria-modal="true">
            <form className="modal-card admin-form" style={{ maxWidth: '460px' }} onSubmit={(e) => void saveAssignBusinessType(e)}>
              <div className="panel-heading">
                <div><span className="eyebrow">BUSINESS TYPE</span><h2>{assigningTenant.name}</h2></div>
                <button className="text-button" type="button" onClick={() => { setAssigningTenant(null); setError(null) }}>Close ✕</button>
              </div>
              {error && <p className="notice error-notice" role="alert">{error}</p>}
              <p className="login-intro" style={{ margin: 0 }}>
                Assigning a business type seeds its default categories, subcategories, and product types without overwriting existing data.
              </p>
              <label>Business Type
                <select required value={assignBusinessTypeId} onChange={(e) => setAssignBusinessTypeId(e.target.value)}>
                  <option value="">Select business type…</option>
                  {businessTypes.map((bt) => <option key={bt.id} value={bt.id}>{bt.name}</option>)}
                </select>
              </label>
              <div className="category-editor-actions">
                <button className="primary-button" type="submit" disabled={assigningSaving}>{assigningSaving ? 'Seeding…' : 'Assign & seed defaults'}</button>
                <button className="secondary-button" type="button" onClick={() => { setAssigningTenant(null); setError(null) }}>Cancel</button>
              </div>
            </form>
          </div>
        )}

        {editingTenant && (
          <div className="modal-backdrop" role="dialog" aria-modal="true">
            <form className="modal-card admin-form" style={{ maxWidth: '480px' }} onSubmit={(e) => void saveTenantSubscription(e)}>
              <div className="panel-heading">
                <div><span className="eyebrow">EDIT COMPANY</span><h2>{editingTenant.name}</h2></div>
                <button className="text-button" type="button" onClick={() => { setEditingTenant(null); setError(null) }}>Close ✕</button>
              </div>
              {error && <p className="notice error-notice" role="alert">{error}</p>}
              <label>Company name<input required value={editName} onChange={(e) => setEditName(e.target.value)} /></label>
              <label>Custom domain (optional)<input placeholder="shop.acmeretail.com" value={editCustomDomain} onChange={(e) => setEditCustomDomain(e.target.value)} /></label>
              <label>Subscription plan
                <select value={editPlanId} onChange={(e) => setEditPlanId(e.target.value)}>
                  {plans.map((p) => <option key={p.id} value={p.id}>{p.name} ({currency.format(p.monthlyPrice)}/mo)</option>)}
                </select>
              </label>
              <div className="admin-form-grid">
                <label>Subscription status
                  <select value={editSubStatus} onChange={(e) => setEditSubStatus(e.target.value)}>
                    <option value="Active">Active</option>
                    <option value="Trial">Trial</option>
                    <option value="Expired">Expired</option>
                    <option value="Suspended">Suspended</option>
                  </select>
                </label>
                <label>Expires on (optional)<input type="date" value={editExpiresAt} onChange={(e) => setEditExpiresAt(e.target.value)} /></label>
              </div>
              <label className="admin-check-label"><input type="checkbox" checked={editIsActive} onChange={(e) => setEditIsActive(e.target.checked)} /> Company active</label>
              <div className="category-editor-actions">
                <button className="primary-button" type="submit" disabled={savingTenant}>{savingTenant ? 'Saving…' : 'Save changes'}</button>
                <button className="secondary-button" type="button" onClick={() => { setEditingTenant(null); setError(null) }}>Cancel</button>
              </div>
            </form>
          </div>
        )}
      </main>
    </div>
  )
}
