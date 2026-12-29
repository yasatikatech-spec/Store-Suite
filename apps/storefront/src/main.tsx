import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.tsx'

const TENANT_KEY = 'storesuite_storefront_tenant'
const urlTenant = new URLSearchParams(window.location.search).get('tenant')?.trim().toLowerCase()
if (urlTenant) {
  window.sessionStorage.setItem(TENANT_KEY, urlTenant)
}
const activeTenant = urlTenant || window.sessionStorage.getItem(TENANT_KEY)

if (activeTenant) {
  const originalFetch = window.fetch.bind(window)
  window.fetch = (input: RequestInfo | URL, init?: RequestInit) => {
    const url = typeof input === 'string' ? input : input instanceof URL ? input.pathname : input.url
    if (url.startsWith('/api/') && !url.startsWith('/api/superadmin')) {
      const headers = new Headers(init?.headers ?? (input instanceof Request ? input.headers : undefined))
      if (!headers.has('X-Tenant-Slug')) {
        headers.set('X-Tenant-Slug', activeTenant)
      }
      return originalFetch(input, { ...init, headers })
    }
    return originalFetch(input, init)
  }
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
