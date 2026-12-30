import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.tsx'

const API_BASE_URL = (import.meta.env.VITE_API_URL ?? '').replace(/\/+$/, '')
const TENANT_KEY = 'storesuite_storefront_tenant'
const urlTenant = new URLSearchParams(window.location.search).get('tenant')?.trim().toLowerCase()
if (urlTenant) {
  window.sessionStorage.setItem(TENANT_KEY, urlTenant)
}
const activeTenant = urlTenant || window.sessionStorage.getItem(TENANT_KEY)

if (activeTenant || API_BASE_URL) {
  const originalFetch = window.fetch.bind(window)
  window.fetch = (input: RequestInfo | URL, init?: RequestInit) => {
    const url = typeof input === 'string' ? input : input instanceof URL ? input.pathname + input.search : input.url
    if (url.startsWith('/api/') && !url.startsWith('/api/superadmin')) {
      const headers = new Headers(init?.headers ?? (input instanceof Request ? input.headers : undefined))
      if (activeTenant && !headers.has('X-Tenant-Slug')) {
        headers.set('X-Tenant-Slug', activeTenant)
      }
      const targetUrl = API_BASE_URL ? `${API_BASE_URL}${url}` : url
      return originalFetch(targetUrl, {
        ...init,
        headers,
        credentials: init?.credentials ?? 'include',
      })
    }
    return originalFetch(input, init)
  }
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
