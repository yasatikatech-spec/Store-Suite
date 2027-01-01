import { useEffect, useState, type FormEvent } from 'react'
import './App.css'
import { ApiError, apiRequest, getTenantSlug, setTenantSlug } from './api'
import {
  CategoriesScreen,
  DashboardScreen,
  FeedbackPhotosScreen,
  ProductTypesScreen,
  ReviewsScreen,
  StockAlertsScreen,
} from './pages/ExistingScreens'
import { BannersScreen, CouponsScreen } from './pages/MarketingScreens'
import {
  AccountScreen,
  MediaCleanupScreen,
  OnlineStoreSettingsScreen,
  RolesScreen,
  SettingsScreen,
  UsersScreen,
} from './pages/AdminConfigScreens'
import {
  BatchesScreen,
  CombosScreen,
  ProductsScreen,
  StockCorrectionsScreen,
} from './pages/CatalogStockScreens'
import { BulkQrPrintScreen } from './pages/BulkQrPrintScreen'
import {
  DailyClosingScreen,
  OnlineOrdersScreen,
  SaleEstimationsScreen,
  SalesScreen,
} from './pages/SalesOrderScreens'
import {
  BankTransactionsScreen,
  ExpensesScreen,
  PurchaseOrdersScreen,
  ReportsScreen,
} from './pages/ProcurementFinanceScreens'
import { SuperAdminScreen } from './pages/SuperAdminScreen'
import type { AdminSession } from './types'

function App() {
  const [csrfToken, setCsrfToken] = useState<string | null>(null)
  const [session, setSession] = useState<AdminSession | null>(null)
  const [authReady, setAuthReady] = useState(false)
  const [loginError, setLoginError] = useState<string | null>(null)
  const [username, setUsername] = useState(() => localStorage.getItem('storesuite_remembered_username') ?? '')
  const [password, setPassword] = useState('')
  const [tenantSlugInput, setTenantSlugInput] = useState(() => getTenantSlug())
  const [rememberMe, setRememberMe] = useState(true)
  const [submitting, setSubmitting] = useState(false)
  const [pathname, setPathname] = useState(() => window.location.pathname)

  useEffect(() => {
    const onPopState = () => setPathname(window.location.pathname)
    window.addEventListener('popstate', onPopState)
    return () => window.removeEventListener('popstate', onPopState)
  }, [])

  function navigate(path: string) {
    if (path === pathname) return
    window.history.pushState(null, '', path)
    setPathname(path)
  }

  const isSuperAdminRoute = pathname === '/superadmin'

  useEffect(() => {
    if (isSuperAdminRoute) return
    const controller = new AbortController()

    async function loadSession() {
      try {
        const antiForgery = await apiRequest<{ requestToken: string }>('/api/auth/antiforgery', {
          signal: controller.signal,
        })
        setCsrfToken(antiForgery.requestToken)
        try {
          const currentSession = await apiRequest<AdminSession>('/api/auth/session', {
            signal: controller.signal,
          })
          setSession(currentSession)
        } catch (error) {
          if (!(error instanceof ApiError) || error.status !== 401) throw error
        }
      } catch (error) {
        if (error instanceof DOMException && error.name === 'AbortError') return
        setLoginError(error instanceof Error ? error.message : 'Unable to reach the admin API.')
      } finally {
        if (!controller.signal.aborted) setAuthReady(true)
      }
    }

    void loadSession()
    return () => controller.abort()
  }, [isSuperAdminRoute])

  useEffect(() => {
    const onBrandingUpdated = (event: Event) => {
      const detail = (event as CustomEvent<{ storeName?: string | null; logoUrl?: string | null; gstEnabled?: boolean; gstin?: string | null }>).detail
      setSession((curr) => (curr ? { ...curr, storeName: detail.storeName, logoUrl: detail.logoUrl, gstEnabled: detail.gstEnabled, gstin: detail.gstin } : curr))
    }
    window.addEventListener('storesuite:branding-updated', onBrandingUpdated)
    return () => window.removeEventListener('storesuite:branding-updated', onBrandingUpdated)
  }, [])

  async function submitLogin(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!csrfToken) return

    setSubmitting(true)
    setLoginError(null)
    setTenantSlug(tenantSlugInput)
    try {
      const signedIn = await apiRequest<AdminSession>(
        '/api/auth/login',
        {
          method: 'POST',
          body: JSON.stringify({ username, password, rememberMe }),
        },
        csrfToken,
      )
      if (rememberMe) {
        localStorage.setItem('storesuite_remembered_username', username.trim())
      } else {
        localStorage.removeItem('storesuite_remembered_username')
      }
      setSession(signedIn)
      setPassword('')
    } catch (error) {
      setLoginError(error instanceof Error ? error.message : 'Sign-in failed.')
    } finally {
      setSubmitting(false)
    }
  }

  async function signOut() {
    if (!csrfToken) return
    try {
      await apiRequest<void>('/api/auth/logout', { method: 'POST' }, csrfToken)
      setSession(null)
      setLoginError(null)
    } catch (error) {
      setLoginError(error instanceof Error ? error.message : 'Unable to sign out.')
    }
  }

  if (isSuperAdminRoute) {
    return <SuperAdminScreen onNavigate={navigate} />
  }

  if (!authReady) {
    return <main className="splash-state"><span className="spinner" />Connecting to store_suite admin…</main>
  }

  if (!session) {
    return (
      <main className="login-shell">
        <section className="login-card">
          <div className="login-brand">
            <span className="brand-mark">S</span>
            <span>store_suite <small>ADMIN</small></span>
          </div>
          <div className="eyebrow">WELCOME BACK</div>
          <h1>Sign in to your workspace</h1>
          <p className="login-intro">Use your existing admin account to continue.</p>
          {loginError && <p className="notice error-notice" role="alert">{loginError}</p>}
          <form className="login-form" method="post" onSubmit={submitLogin}>
            <label>
              Company slug (optional for default)
              <input
                name="tenantSlug"
                autoComplete="organization"
                placeholder="e.g. acme-retail"
                value={tenantSlugInput}
                onChange={(event) => setTenantSlugInput(event.target.value)}
              />
            </label>
            <label>
              Username
              <input
                name="username"
                autoComplete="username"
                autoFocus
                required
                value={username}
                onChange={(event) => setUsername(event.target.value)}
              />
            </label>
            <label>
              Password
              <input
                name="password"
                type="password"
                autoComplete="current-password"
                required
                value={password}
                onChange={(event) => setPassword(event.target.value)}
              />
            </label>
            <label className="remember-label">
              <input type="checkbox" checked={rememberMe} onChange={(event) => setRememberMe(event.target.checked)} />
              Remember me
            </label>
            <button className="primary-button" type="submit" disabled={submitting || !csrfToken}>
              {submitting ? 'Signing in…' : 'Sign in'}
            </button>
          </form>
        </section>
      </main>
    )
  }

  const screenProps = {
    csrfToken,
    session,
    onSignOut: () => void signOut(),
    onNavigate: navigate,
  }

  if (pathname === '/categories' && session.modules.includes('Categories')) {
    return <CategoriesScreen {...screenProps} />
  }
  if (pathname === '/product-types' && session.modules.includes('ProductTypes')) {
    return <ProductTypesScreen {...screenProps} />
  }
  if (pathname === '/products' && session.modules.includes('Products')) {
    return <ProductsScreen {...screenProps} />
  }
  if (pathname === '/qr-labels' && session.modules.includes('QrLabels')) {
    return <BulkQrPrintScreen {...screenProps} />
  }
  if (pathname === '/batches' && session.modules.includes('Batches')) {
    return <BatchesScreen {...screenProps} />
  }
  if (pathname === '/stock-corrections' && session.modules.includes('StockCorrections')) {
    return <StockCorrectionsScreen {...screenProps} />
  }
  if (pathname === '/combos' && session.modules.includes('Combos')) {
    return <CombosScreen {...screenProps} />
  }
  if (pathname === '/sales' && session.modules.includes('Sales')) {
    return <SalesScreen {...screenProps} />
  }
  if (pathname === '/online-orders' && session.modules.includes('OnlineStore')) {
    return <OnlineOrdersScreen {...screenProps} />
  }
  if (pathname === '/sale-estimations' && session.modules.includes('Sales')) {
    return <SaleEstimationsScreen {...screenProps} />
  }
  if (pathname === '/daily-closing' && session.modules.includes('Sales')) {
    return <DailyClosingScreen {...screenProps} />
  }
  if (pathname === '/purchase-orders' && session.modules.includes('PurchaseOrders')) {
    return <PurchaseOrdersScreen {...screenProps} />
  }
  if (pathname === '/expenses' && session.modules.includes('Expenses')) {
    return <ExpensesScreen {...screenProps} />
  }
  if (pathname === '/bank-transactions' && session.modules.includes('BankTransactions')) {
    return <BankTransactionsScreen {...screenProps} />
  }
  if (pathname === '/reports' && session.modules.includes('Reports')) {
    return <ReportsScreen {...screenProps} />
  }
  if (pathname === '/banners' && session.modules.includes('Banners')) {
    return <BannersScreen {...screenProps} />
  }
  if (pathname === '/coupons' && session.modules.includes('Coupons')) {
    return <CouponsScreen {...screenProps} />
  }
  if (pathname === '/reviews' && session.modules.includes('Reviews')) {
    return <ReviewsScreen {...screenProps} />
  }
  if (pathname === '/feedback-photos' && session.modules.includes('FeedbackPhotos')) {
    return <FeedbackPhotosScreen {...screenProps} />
  }
  if (pathname === '/stock-alerts' && session.modules.includes('StockAlerts')) {
    return <StockAlertsScreen {...screenProps} />
  }
  if (
    pathname === '/online-store-settings' &&
    ['OnlineStore', 'Banners', 'Combos', 'Coupons', 'Reviews', 'FeedbackPhotos', 'StockAlerts'].some((m) =>
      session.modules.includes(m),
    )
  ) {
    return <OnlineStoreSettingsScreen {...screenProps} />
  }
  if (pathname === '/roles' && session.modules.includes('Roles')) {
    return <RolesScreen {...screenProps} />
  }
  if (pathname === '/users' && session.modules.includes('Roles')) {
    return <UsersScreen {...screenProps} />
  }
  if (pathname === '/settings' && session.modules.includes('Roles')) {
    return <SettingsScreen {...screenProps} />
  }
  if (pathname === '/media-cleanup' && session.modules.includes('Roles')) {
    return <MediaCleanupScreen {...screenProps} />
  }
  if (pathname === '/account') {
    return <AccountScreen {...screenProps} />
  }

  if (!session.modules.includes('Dashboard')) {
    return (
      <main className="splash-state access-state">
        <p role="alert">Your role does not have access to this admin module.</p>
        <button className="text-button" type="button" onClick={() => void signOut()}>Sign out</button>
      </main>
    )
  }

  return <DashboardScreen {...screenProps} />
}

export default App
