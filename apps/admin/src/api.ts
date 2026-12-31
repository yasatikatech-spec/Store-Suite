export type ApiProblem = {
  title?: string
  detail?: string
}

export class ApiError extends Error {
  readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.status = status
  }
}

export const currency = new Intl.NumberFormat('en-IN', {
  style: 'currency',
  currency: 'INR',
  maximumFractionDigits: 2,
})

export const integerCurrency = new Intl.NumberFormat('en-IN', {
  style: 'currency',
  currency: 'INR',
  maximumFractionDigits: 0,
})

export function formatDate(value: string | null | undefined): string {
  if (!value) return '—'
  const d = new Date(value)
  if (Number.isNaN(d.getTime())) return value
  return new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium' }).format(d)
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) return '—'
  const d = new Date(value)
  if (Number.isNaN(d.getTime())) return value
  return new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' }).format(d)
}

const TENANT_STORAGE_KEY = 'storesuite_tenant_slug'

export function getTenantSlug(): string {
  return window.localStorage.getItem(TENANT_STORAGE_KEY) ?? ''
}

export function setTenantSlug(slug: string): void {
  const cleaned = slug.trim().toLowerCase()
  if (cleaned) {
    window.localStorage.setItem(TENANT_STORAGE_KEY, cleaned)
  } else {
    window.localStorage.removeItem(TENANT_STORAGE_KEY)
  }
}

const API_BASE_URL = (import.meta.env.VITE_API_URL ?? '').replace(/\/+$/, '')

function resolveApiUrl(path: string): string {
  return API_BASE_URL && path.startsWith('/api/') ? `${API_BASE_URL}${path}` : path
}

let latestAdminCsrfToken: string | null = null
let latestSuperAdminCsrfToken: string | null = null

async function refreshCsrfToken(path: string): Promise<string> {
  const isSuperAdmin = path.startsWith('/api/superadmin')
  const endpoint = isSuperAdmin ? '/api/superadmin/auth/antiforgery' : '/api/auth/antiforgery'
  const response = await fetch(resolveApiUrl(endpoint), { credentials: 'include' })
  if (!response.ok) {
    throw new ApiError(`Request failed (${response.status}).`, response.status)
  }
  const data = (await response.json()) as { requestToken: string }
  if (isSuperAdmin) {
    latestSuperAdminCsrfToken = data.requestToken
  } else {
    latestAdminCsrfToken = data.requestToken
  }
  return data.requestToken
}

export async function apiRequest<T>(
  path: string,
  init: RequestInit = {},
  requestToken?: string | null,
): Promise<T> {
  const isSuperAdmin = path.startsWith('/api/superadmin')
  const send = async (token: string | null | undefined) => {
    const headers = new Headers(init.headers)
    if (init.body && !(init.body instanceof FormData)) headers.set('Content-Type', 'application/json')
    if (token) headers.set('X-XSRF-TOKEN', token)
    if (!isSuperAdmin) {
      const slug = getTenantSlug()
      if (slug && !headers.has('X-Tenant-Slug')) headers.set('X-Tenant-Slug', slug)
    }
    return fetch(resolveApiUrl(path), { ...init, headers, credentials: 'include' })
  }

  const cachedToken = isSuperAdmin ? latestSuperAdminCsrfToken : latestAdminCsrfToken
  const effectiveToken = requestToken ? (cachedToken ?? requestToken) : requestToken
  let response = await send(effectiveToken)

  if (!response.ok && response.status === 400 && requestToken) {
    let problem: ApiProblem = {}
    try {
      problem = (await response.clone().json()) as ApiProblem
    } catch {
      // ignore parse failure here; handled below
    }
    if (problem.title === 'Invalid anti-forgery token') {
      const freshToken = await refreshCsrfToken(path)
      response = await send(freshToken)
    }
  }

  if (!response.ok) {
    let problem: ApiProblem = {}
    try {
      problem = (await response.json()) as ApiProblem
    } catch {
      throw new ApiError(`Request failed (${response.status}).`, response.status)
    }
    throw new ApiError(problem.detail ?? problem.title ?? `Request failed (${response.status}).`, response.status)
  }
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

export function generateSkuFromName(name: string): string {
  const words = name
    .toUpperCase()
    .replace(/[^A-Z0-9\s]+/g, ' ')
    .trim()
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((w) => w.slice(0, 3))
  const prefix = words.length > 0 ? words.join('-') : 'PRD'
  const suffix = Math.floor(1000 + Math.random() * 9000)
  return `${prefix}-${suffix}`
}
