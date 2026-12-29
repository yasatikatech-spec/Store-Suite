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

export async function apiRequest<T>(
  path: string,
  init: RequestInit = {},
  requestToken?: string | null,
): Promise<T> {
  const headers = new Headers(init.headers)
  if (init.body && !(init.body instanceof FormData)) headers.set('Content-Type', 'application/json')
  if (requestToken) headers.set('X-XSRF-TOKEN', requestToken)
  if (!path.startsWith('/api/superadmin')) {
    const slug = getTenantSlug()
    if (slug && !headers.has('X-Tenant-Slug')) headers.set('X-Tenant-Slug', slug)
  }

  const response = await fetch(path, { ...init, headers, credentials: 'include' })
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
