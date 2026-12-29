import type { ReactNode } from 'react'
import type { AdminSession } from '../types'

type NavItem = {
  key: string
  moduleKey?: string
  label: string
  href: string
  icon: string
}

type NavGroup = {
  caption: string
  items: NavItem[]
}

const NAV_GROUPS: NavGroup[] = [
  {
    caption: 'OVERVIEW',
    items: [
      { key: 'Dashboard', moduleKey: 'Dashboard', label: 'Dashboard', href: '/', icon: '⌂' },
      { key: 'Reports', moduleKey: 'Reports', label: 'Reports', href: '/reports', icon: '▤' },
    ],
  },
  {
    caption: 'CATALOG & STOCK',
    items: [
      { key: 'Products', moduleKey: 'Products', label: 'Products', href: '/products', icon: '◫' },
      { key: 'ProductTypes', moduleKey: 'ProductTypes', label: 'Product types', href: '/product-types', icon: '◈' },
      { key: 'Categories', moduleKey: 'Categories', label: 'Categories', href: '/categories', icon: '▦' },
      { key: 'Batches', moduleKey: 'Batches', label: 'Batches', href: '/batches', icon: '❐' },
      { key: 'StockCorrections', moduleKey: 'StockCorrections', label: 'Stock corrections', href: '/stock-corrections', icon: '±' },
      { key: 'Combos', moduleKey: 'Combos', label: 'Product combos', href: '/combos', icon: '❖' },
    ],
  },
  {
    caption: 'SALES & ORDERS',
    items: [
      { key: 'Sales', moduleKey: 'Sales', label: 'Sales & POS', href: '/sales', icon: '₹' },
      { key: 'OnlineOrders', moduleKey: 'Sales', label: 'Online orders', href: '/online-orders', icon: '⛟' },
      { key: 'SaleEstimations', moduleKey: 'Sales', label: 'Estimations', href: '/sale-estimations', icon: '≡' },
    ],
  },
  {
    caption: 'PROCUREMENT & FINANCE',
    items: [
      { key: 'PurchaseOrders', moduleKey: 'PurchaseOrders', label: 'Purchase orders', href: '/purchase-orders', icon: '⬒' },
      { key: 'Partners', moduleKey: 'Partners', label: 'Partners', href: '/partners', icon: '⇄' },
      { key: 'Expenses', moduleKey: 'Expenses', label: 'Expenses', href: '/expenses', icon: '⊖' },
      { key: 'BankTransactions', moduleKey: 'BankTransactions', label: 'Bank ledger', href: '/bank-transactions', icon: '🏛' },
    ],
  },
  {
    caption: 'STOREFRONT',
    items: [
      { key: 'Banners', moduleKey: 'Banners', label: 'Banners', href: '/banners', icon: '▭' },
      { key: 'Coupons', moduleKey: 'Coupons', label: 'Coupons', href: '/coupons', icon: '％' },
      { key: 'Reviews', moduleKey: 'Reviews', label: 'Reviews', href: '/reviews', icon: '★' },
      { key: 'FeedbackPhotos', moduleKey: 'FeedbackPhotos', label: 'Feedback photos', href: '/feedback-photos', icon: '▧' },
      { key: 'StockAlerts', moduleKey: 'StockAlerts', label: 'Stock alerts', href: '/stock-alerts', icon: '!' },
    ],
  },
  {
    caption: 'ADMINISTRATION',
    items: [
      { key: 'Users', moduleKey: 'Roles', label: 'Users', href: '/users', icon: '☺' },
      { key: 'Roles', moduleKey: 'Roles', label: 'Roles & access', href: '/roles', icon: '⚿' },
      { key: 'Settings', moduleKey: 'Roles', label: 'Store settings', href: '/settings', icon: '⚙' },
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
  return (
    <div className="admin-shell">
      <aside className="sidebar">
        <a
          className="admin-brand"
          href="/"
          aria-label="store_suite admin home"
          onClick={(e) => {
            e.preventDefault()
            onNavigate('/')
          }}
        >
          <span className="brand-mark">S</span>
          <span>store_suite<small>ADMIN</small></span>
        </a>
        <nav className="sidebar-nav" aria-label="Admin navigation">
          {NAV_GROUPS.map((group) => {
            const visibleItems = group.items.filter(
              (item) => !item.moduleKey || session.modules.includes(item.moduleKey),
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
          {actions && <div className="topbar-actions">{actions}</div>}
        </header>
        {children}
      </main>
    </div>
  )
}
