import { useEffect, useState, type FormEvent } from 'react'
import { ApiError, apiRequest, formatDate, setTenantSlug } from '../api'

type SuperAdminSession = {
  email: string
  displayName: string
}

type TenantSummary = {
  id: number
  name: string
  slug: string
  customDomain: string | null
  planName: string
  isActive: boolean
  databaseName: string
  createdAt: string
}

export function SuperAdminScreen({
  csrfToken,
  onNavigate,
}: {
  csrfToken: string | null
  onNavigate: (path: string) => void
}) {
  const [session, setSession] = useState<SuperAdminSession | null>(null)
  const [ready, setReady] = useState(false)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [loginError, setLoginError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const [tenants, setTenants] = useState<TenantSummary[]>([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  const [companyName, setCompanyName] = useState('')
  const [slug, setSlug] = useState('')
  const [planName, setPlanName] = useState('Starter')
  const [customDomain, setCustomDomain] = useState('')
  const [adminEmail, setAdminEmail] = useState('')
  const [adminPassword, setAdminPassword] = useState('')
  const [connectionString, setConnectionString] = useState('')
  const [creating, setCreating] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<SuperAdminSession>('/api/superadmin/auth/session', { signal: controller.signal })
      .then((s) => {
        setSession(s)
        setLoading(true)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        if (!(err instanceof ApiError) || err.status !== 401) {
          setLoginError(err instanceof Error ? err.message : 'Unable to reach SuperAdmin API.')
        }
      })
      .finally(() => { if (!controller.signal.aborted) setReady(true) })
    return () => controller.abort()
  }, [])

  useEffect(() => {
    if (!session) return
    const controller = new AbortController()
    apiRequest<TenantSummary[]>('/api/superadmin/tenants', { signal: controller.signal })
      .then(setTenants)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load companies.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [session, refreshKey])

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
    setCreating(true); setError(null); setNotice(null)
    try {
      const created = await apiRequest<TenantSummary>(
        '/api/superadmin/tenants',
        {
          method: 'POST',
          body: JSON.stringify({
            name: companyName,
            slug,
            planName,
            customDomain: customDomain || null,
            adminEmail,
            adminPassword,
            connectionString: connectionString || null,
          }),
        },
        csrfToken,
      )
      setNotice(`Company "${created.name}" provisioned with database "${created.databaseName}".`)
      setCompanyName(''); setSlug(''); setCustomDomain(''); setAdminEmail(''); setAdminPassword(''); setConnectionString('')
      setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create company.')
    } finally { setCreating(false) }
  }

  async function toggleStatus(t: TenantSummary) {
    if (!csrfToken) return
    setError(null); setNotice(null)
    try {
      await apiRequest<TenantSummary>(
        `/api/superadmin/tenants/${t.id}`,
        {
          method: 'PUT',
          body: JSON.stringify({
            name: t.name,
            planName: t.planName,
            customDomain: t.customDomain,
            isActive: !t.isActive,
          }),
        },
        csrfToken,
      )
      setNotice(`${t.name} ${t.isActive ? 'suspended' : 'activated'}.`)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update status.')
    }
  }

  async function migrateTenant(t: TenantSummary) {
    if (!csrfToken) return
    setError(null); setNotice(null)
    try {
      await apiRequest<void>(`/api/superadmin/tenants/${t.id}/migrate`, { method: 'POST' }, csrfToken)
      setNotice(`Migrations applied to ${t.databaseName}.`)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Migration failed.')
    }
  }

  function openTenantAdmin(t: TenantSummary) {
    setTenantSlug(t.slug)
    onNavigate('/')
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
          <p className="login-intro">Manage SaaS companies, isolated tenant databases, and plans.</p>
          {loginError && <p className="notice error-notice" role="alert">{loginError}</p>}
          <form className="login-form" onSubmit={(e) => void login(e)}>
            <label>Email<input type="email" required autoFocus value={email} onChange={(e) => setEmail(e.target.value)} /></label>
            <label>Password<input type="password" required value={password} onChange={(e) => setPassword(e.target.value)} /></label>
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
      <aside className="sidebar">
        <div className="admin-brand">
          <span className="brand-mark">S</span>
          <span>store_suite<small>SUPERADMIN</small></span>
        </div>
        <div className="sidebar-caption">PLATFORM</div>
        <div className="sidebar-link active"><span className="nav-icon">◈</span><span className="nav-label">Companies</span></div>
        <div className="sidebar-bottom">
          <div className="user-avatar">SA</div>
          <div className="user-info"><strong>{session.displayName}</strong><span>{session.email}</span></div>
          <button className="signout-button" type="button" aria-label="Sign out" onClick={() => void logout()}>↪</button>
        </div>
      </aside>
      <main className="admin-content admin-module-content">
        <header className="topbar">
          <div><span className="eyebrow">MULTI-TENANT SAAS</span><h1>Companies & databases</h1></div>
          <div className="topbar-actions">
            <button className="secondary-button" type="button" onClick={() => onNavigate('/')}>Company Admin ↗</button>
          </div>
        </header>

        {error && <p className="notice error-notice" role="alert">{error}</p>}
        {notice && <p className="notice success-notice" role="status">{notice}</p>}

        <div className="admin-two-col">
          <section className="panel admin-panel">
            <div className="admin-toolbar">
              <h2>Registered companies ({tenants.length})</h2>
            </div>
            {loading ? <p className="empty-state">Loading companies…</p> : tenants.length === 0 ? <p className="empty-state">No companies provisioned yet.</p> : (
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead><tr><th>Company</th><th>Database</th><th>Plan</th><th>Status</th><th>Created</th><th /></tr></thead>
                  <tbody>
                    {tenants.map((t) => (
                      <tr key={t.id}>
                        <td><strong>{t.name}</strong><small>{t.slug}{t.customDomain ? ` · ${t.customDomain}` : ''}</small></td>
                        <td><code>{t.databaseName}</code></td>
                        <td><span className="badge info">{t.planName}</span></td>
                        <td><span className={`badge ${t.isActive ? 'success' : 'danger'}`}>{t.isActive ? 'Active' : 'Suspended'}</span></td>
                        <td>{formatDate(t.createdAt)}</td>
                        <td className="row-actions">
                          <button className="text-button" type="button" onClick={() => openTenantAdmin(t)}>Open Admin</button>
                          <button className="text-button" type="button" onClick={() => void migrateTenant(t)}>Migrate DB</button>
                          <button className="text-button danger-text" type="button" onClick={() => void toggleStatus(t)}>{t.isActive ? 'Suspend' : 'Activate'}</button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          <form className="panel admin-panel admin-form" onSubmit={(e) => void createCompany(e)}>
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
              <label>Plan
                <select value={planName} onChange={(e) => setPlanName(e.target.value)}>
                  <option value="Starter">Starter</option>
                  <option value="Growth">Growth</option>
                  <option value="Enterprise">Enterprise</option>
                </select>
              </label>
            </div>
            <label>Custom domain (optional)<input placeholder="shop.acmeretail.com" value={customDomain} onChange={(e) => setCustomDomain(e.target.value)} /></label>
            <div className="admin-form-grid">
              <label>Initial admin email<input type="email" required placeholder="admin@acmeretail.com" value={adminEmail} onChange={(e) => setAdminEmail(e.target.value)} /></label>
              <label>Initial admin password<input type="password" required minLength={6} value={adminPassword} onChange={(e) => setAdminPassword(e.target.value)} /></label>
            </div>
            <label>Custom DB connection string (optional — auto-created if blank)<input placeholder="Leave blank to auto-create PostgreSQL DB" value={connectionString} onChange={(e) => setConnectionString(e.target.value)} /></label>
            <button className="primary-button" type="submit" disabled={creating}>
              {creating ? 'Provisioning database…' : 'Create company & database'}
            </button>
          </form>
        </div>
      </main>
    </div>
  )
}
