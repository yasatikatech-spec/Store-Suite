import { useEffect, useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import type { AdminSession } from '../types'

const FONT_SIZE_STORAGE_KEY = 'store-suite.admin.font-size'
const SIDEBAR_SCROLL_KEY = 'store-suite.admin.sidebar-scroll'
const FONT_SIZE_OPTIONS = ['0.9', '1', '1.1', '1.2'] as const
type FontSizeScale = (typeof FONT_SIZE_OPTIONS)[number]

function getSavedFontSize(): FontSizeScale {
  const savedValue = window.localStorage.getItem(FONT_SIZE_STORAGE_KEY)
  return FONT_SIZE_OPTIONS.find((option) => option === savedValue) ?? '1'
}

type NavItem = {
  key: string
  moduleKey?: string
  anyOfModules?: string[]
  label: string
  href: string
  icon: string
}

const ONLINE_STORE_MODULES = ['OnlineStore', 'Banners', 'Combos', 'Coupons', 'Reviews', 'FeedbackPhotos', 'StockAlerts']

type NavGroup = {
  caption: string
  items: NavItem[]
}

const NAV_GROUPS: NavGroup[] = [
  {
    caption: 'DAILY',
    items: [
      { key: 'Dashboard', moduleKey: 'Dashboard', label: 'Dashboard', href: '/', icon: '⌂' },
      { key: 'Sales', moduleKey: 'Sales', label: 'Sales & POS', href: '/sales', icon: '₹' },
      { key: 'SaleEstimations', moduleKey: 'Sales', label: 'Estimations', href: '/sale-estimations', icon: '≡' },
      { key: 'DailyClosing', moduleKey: 'Sales', label: 'Daily closing', href: '/daily-closing', icon: '✓' },
    ],
  },
  {
    caption: 'INVENTORY',
    items: [
      { key: 'Products', moduleKey: 'Products', label: 'Products', href: '/products', icon: '◫' },
      { key: 'QrLabels', moduleKey: 'QrLabels', label: 'Bulk QR print', href: '/qr-labels', icon: '⊞' },
      { key: 'Categories', moduleKey: 'Categories', label: 'Categories', href: '/categories', icon: '▦' },
      { key: 'Batches', moduleKey: 'Batches', label: 'Batches', href: '/batches', icon: '❐' },
      { key: 'PurchaseOrders', moduleKey: 'PurchaseOrders', label: 'Purchase orders', href: '/purchase-orders', icon: '⬒' },
      { key: 'StockCorrections', moduleKey: 'StockCorrections', label: 'Stock corrections', href: '/stock-corrections', icon: '±' },
      { key: 'ProductTypes', moduleKey: 'ProductTypes', label: 'Product types', href: '/product-types', icon: '◈' },
    ],
  },
  {
    caption: 'FINANCE',
    items: [
      { key: 'Expenses', moduleKey: 'Expenses', label: 'Expenses', href: '/expenses', icon: '⊖' },
      { key: 'BankTransactions', moduleKey: 'BankTransactions', label: 'Bank ledger', href: '/bank-transactions', icon: '◩' },
      { key: 'Reports', moduleKey: 'Reports', label: 'Reports', href: '/reports', icon: '▤' },
    ],
  },
  {
    caption: 'ONLINE STORE',
    items: [
      { key: 'OnlineOrders', moduleKey: 'OnlineStore', label: 'Online orders', href: '/online-orders', icon: '↗' },
      { key: 'Banners', moduleKey: 'Banners', label: 'Banners', href: '/banners', icon: '▭' },
      { key: 'Combos', moduleKey: 'Combos', label: 'Product combos', href: '/combos', icon: '❖' },
      { key: 'Coupons', moduleKey: 'Coupons', label: 'Coupons', href: '/coupons', icon: '%' },
      { key: 'Reviews', moduleKey: 'Reviews', label: 'Reviews', href: '/reviews', icon: '★' },
      { key: 'FeedbackPhotos', moduleKey: 'FeedbackPhotos', label: 'Feedback photos', href: '/feedback-photos', icon: '▧' },
      { key: 'StockAlerts', moduleKey: 'StockAlerts', label: 'Stock alerts', href: '/stock-alerts', icon: '!' },
      { key: 'OnlineStoreSettings', anyOfModules: ONLINE_STORE_MODULES, label: 'Online store settings', href: '/online-store-settings', icon: '⚙' },
    ],
  },
  {
    caption: 'SETTINGS',
    items: [
      { key: 'Settings', moduleKey: 'Roles', label: 'Store settings', href: '/settings', icon: '⚙' },
      { key: 'Users', moduleKey: 'Roles', label: 'Users', href: '/users', icon: '☺' },
      { key: 'Roles', moduleKey: 'Roles', label: 'Roles & access', href: '/roles', icon: '⚿' },
      { key: 'MediaCleanup', moduleKey: 'Roles', label: 'Media cleanup', href: '/media-cleanup', icon: '⌫' },
      { key: 'Account', label: 'My account', href: '/account', icon: '◉' },
    ],
  },
]

export function AdminModuleShell({
  activeModule,
  title,
  eyebrow,
  session,
  onSignOut,
  onNavigate,
  actions,
  children,
}: {
  activeModule: string
  title: string
  eyebrow: string
  session: AdminSession
  onSignOut: () => void
  onNavigate: (path: string) => void
  actions?: ReactNode
  children: ReactNode
}) {
  const [fontSize, setFontSize] = useState<FontSizeScale>(getSavedFontSize)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const navRef = useRef<HTMLElement | null>(null)

  useLayoutEffect(() => {
    const saved = window.sessionStorage.getItem(SIDEBAR_SCROLL_KEY)
    if (saved && navRef.current) {
      const top = Number(saved)
      if (Number.isFinite(top) && top > 0) {
        navRef.current.scrollTop = top
      }
    }
  }, [])

  function handleNavScroll() {
    if (navRef.current) {
      window.sessionStorage.setItem(SIDEBAR_SCROLL_KEY, String(navRef.current.scrollTop))
    }
  }

  useEffect(() => {
    document.documentElement.style.setProperty('--admin-font-scale', fontSize)
    window.localStorage.setItem(FONT_SIZE_STORAGE_KEY, fontSize)
  }, [fontSize])

  const brandName = session.storeName?.trim() || 'store_suite'
  const brandInitial = brandName.slice(0, 1).toUpperCase() || 'S'

  return (
    <div className="admin-shell">
      <div className="mobile-nav-bar">
        <a
          className="admin-brand"
          href="/"
          onClick={(e) => {
            e.preventDefault()
            setMobileNavOpen(false)
            onNavigate('/')
          }}
        >
          {session.logoUrl
            ? <img className="brand-logo-img" src={session.logoUrl} alt={brandName} />
            : <span className="brand-mark">{brandInitial}</span>}
          <span>{brandName}<small>ADMIN</small></span>
        </a>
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
        <a
          className="admin-brand"
          href="/"
          aria-label="store_suite admin home"
          onClick={(e) => {
            e.preventDefault()
            onNavigate('/')
          }}
        >
          {session.logoUrl
            ? <img className="brand-logo-img" src={session.logoUrl} alt={brandName} />
            : <span className="brand-mark">{brandInitial}</span>}
          <span>{brandName}<small>ADMIN</small></span>
        </a>
        <nav
          ref={navRef}
          className="sidebar-nav"
          aria-label="Admin navigation"
          onScroll={handleNavScroll}
        >
          {NAV_GROUPS.map((group) => {
            const visibleItems = group.items.filter(
              (item) =>
                (!item.moduleKey || session.modules.includes(item.moduleKey)) &&
                (!item.anyOfModules || item.anyOfModules.some((m) => session.modules.includes(m))),
            )
            if (visibleItems.length === 0) return null
            return (
              <div key={group.caption} className="sidebar-group">
                <div className="sidebar-caption">{group.caption}</div>
                {visibleItems.map((link) => (
                  <a
                    className={`sidebar-link${activeModule === link.key ? ' active' : ''}`}
                    href={link.href}
                    key={link.key}
                    onClick={(e) => {
                      e.preventDefault()
                      setMobileNavOpen(false)
                      onNavigate(link.href)
                    }}
                  >
                    <span className="nav-icon">{link.icon}</span>
                    <span className="nav-label">{link.label}</span>
                  </a>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-bottom">
          <div className="user-avatar">{session.username.slice(0, 1).toUpperCase()}</div>
          <div className="user-info">
            <strong>{session.username}</strong>
            <span>{session.roles.join(', ')}</span>
          </div>
          <button className="signout-button" type="button" aria-label="Sign out" onClick={onSignOut}>↪</button>
        </div>
      </aside>
      <main className="admin-content admin-module-content">
        <header className="topbar">
          <div>
            <span className="eyebrow">{eyebrow}</span>
            <h1>{title}</h1>
          </div>
          <div className="topbar-actions">
            <label className="font-size-control">
              <span>Text size</span>
              <select
                aria-label="Text size"
                value={fontSize}
                onChange={(event) => {
                  const selectedSize = FONT_SIZE_OPTIONS.find((option) => option === event.target.value)
                  if (selectedSize) setFontSize(selectedSize)
                }}
              >
                <option value="0.9">Small</option>
                <option value="1">Default</option>
                <option value="1.1">Large</option>
                <option value="1.2">Extra large</option>
              </select>
            </label>
            {actions}
          </div>
        </header>
        {children}
      </main>
    </div>
  )
}
