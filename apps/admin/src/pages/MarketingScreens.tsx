import { useEffect, useState, type FormEvent } from 'react'
import { apiRequest, currency, formatDate } from '../api'
import { AdminModuleShell } from '../components/AdminModuleShell'
import type { ScreenProps } from '../types'

type Banner = {
  id: number
  imageUrl: string
  linkUrl: string | null
  displayOrder: number
  isActive: boolean
}

type Coupon = {
  id: number
  code: string
  discountType: 'Percentage' | 'FixedAmount' | string
  discountValue: number
  minOrderAmount: number | null
  expiryDate: string | null
  maxUsageCount: number | null
  usageCount: number
  isActive: boolean
}

export function BannersScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [banners, setBanners] = useState<Banner[]>([])
  const [editingId, setEditingId] = useState<number | null>(null)
  const [linkUrl, setLinkUrl] = useState('')
  const [displayOrder, setDisplayOrder] = useState(0)
  const [isActive, setIsActive] = useState(true)
  const [imageUrl, setImageUrl] = useState('')
  const [imageFile, setImageFile] = useState<File | null>(null)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<Banner[]>('/api/admin/banners', { signal: controller.signal })
      .then((data) => {
        setBanners(data)
        if (editingId === null) setDisplayOrder(data.length)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load banners.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey, editingId])

  function resetForm() {
    setEditingId(null)
    setLinkUrl('')
    setDisplayOrder(banners.length)
    setIsActive(true)
    setImageUrl('')
    setImageFile(null)
  }

  function startEdit(banner: Banner) {
    setEditingId(banner.id)
    setLinkUrl(banner.linkUrl ?? '')
    setDisplayOrder(banner.displayOrder)
    setIsActive(banner.isActive)
    setImageUrl(banner.imageUrl)
    setImageFile(null)
    setError(null)
    setNotice(null)
  }

  async function saveBanner(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true)
    setError(null)
    setNotice(null)
    const body = new FormData()
    body.set('LinkUrl', linkUrl)
    body.set('DisplayOrder', String(displayOrder))
    body.set('IsActive', String(isActive))
    body.set('ImageUrl', imageUrl)
    if (imageFile) body.set('ImageFile', imageFile)

    try {
      await apiRequest<Banner>(
        editingId === null ? '/api/admin/banners' : `/api/admin/banners/${editingId}`,
        { method: editingId === null ? 'POST' : 'PUT', body },
        csrfToken,
      )
      setNotice(editingId === null ? 'Banner created.' : 'Banner updated.')
      resetForm()
      setLoading(true)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save banner.')
    } finally {
      setSaving(false)
    }
  }

  async function deleteBanner(banner: Banner) {
    if (!csrfToken || !window.confirm('Delete this banner?')) return
    setError(null)
    setNotice(null)
    try {
      await apiRequest<void>(`/api/admin/banners/${banner.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Banner deleted.')
      setLoading(true)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete banner.')
    }
  }

  return (
    <AdminModuleShell activeModule="Banners" title="Storefront banners" eyebrow="MARKETING" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar">
            <h2>{banners.length} banners</h2>
            <button className="secondary-button" type="button" onClick={resetForm}>New banner</button>
          </div>
          {loading ? <p className="empty-state">Loading banners…</p> : banners.length === 0 ? <p className="empty-state">No banners yet.</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Image</th><th>Link</th><th>Order</th><th>Status</th><th /></tr></thead>
                <tbody>
                  {banners.map((b) => (
                    <tr key={b.id}>
                      <td><img className="thumb-sm" src={b.imageUrl} alt="Banner" /></td>
                      <td>{b.linkUrl || '—'}</td>
                      <td>{b.displayOrder}</td>
                      <td><span className={`badge ${b.isActive ? 'success' : ''}`}>{b.isActive ? 'Active' : 'Inactive'}</span></td>
                      <td className="row-actions">
                        <button className="text-button" type="button" onClick={() => startEdit(b)}>Edit</button>
                        <button className="text-button danger-text" type="button" onClick={() => void deleteBanner(b)}>Delete</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <form className="panel admin-panel admin-form" onSubmit={(e) => void saveBanner(e)}>
          <div className="panel-heading"><div><span className="eyebrow">{editingId === null ? 'NEW ENTRY' : `EDITING #${editingId}`}</span><h2>{editingId === null ? 'Add banner' : 'Edit banner'}</h2></div></div>
          {imageUrl && <img className="category-image-preview" src={imageUrl} alt="Banner preview" />}
          <label>Banner image<input type="file" accept="image/*" required={editingId === null && !imageUrl} onChange={(e) => setImageFile(e.target.files?.[0] ?? null)} /></label>
          <label>Link URL<input placeholder="/catalog?categoryId=1" value={linkUrl} onChange={(e) => setLinkUrl(e.target.value)} /></label>
          <label>Display order<input type="number" value={displayOrder} onChange={(e) => setDisplayOrder(Number(e.target.value))} /></label>
          <label className="admin-check-label"><input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} /> Active</label>
          <div className="category-editor-actions">
            <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : editingId === null ? 'Create banner' : 'Save changes'}</button>
            {editingId !== null && <button className="secondary-button" type="button" onClick={resetForm}>Cancel</button>}
          </div>
        </form>
      </div>
    </AdminModuleShell>
  )
}

export function CouponsScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [coupons, setCoupons] = useState<Coupon[]>([])
  const [editingId, setEditingId] = useState<number | null>(null)
  const [code, setCode] = useState('')
  const [discountType, setDiscountType] = useState<'Percentage' | 'FixedAmount'>('Percentage')
  const [discountValue, setDiscountValue] = useState('10')
  const [minOrderAmount, setMinOrderAmount] = useState('')
  const [expiryDate, setExpiryDate] = useState('')
  const [maxUsageCount, setMaxUsageCount] = useState('')
  const [isActive, setIsActive] = useState(true)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<Coupon[]>('/api/admin/coupons', { signal: controller.signal })
      .then(setCoupons)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load coupons.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  function resetForm() {
    setEditingId(null); setCode(''); setDiscountType('Percentage'); setDiscountValue('10')
    setMinOrderAmount(''); setExpiryDate(''); setMaxUsageCount(''); setIsActive(true)
  }

  function startEdit(c: Coupon) {
    setEditingId(c.id); setCode(c.code)
    setDiscountType(c.discountType === 'FixedAmount' ? 'FixedAmount' : 'Percentage')
    setDiscountValue(String(c.discountValue))
    setMinOrderAmount(c.minOrderAmount !== null ? String(c.minOrderAmount) : '')
    setExpiryDate(c.expiryDate ? c.expiryDate.slice(0, 10) : '')
    setMaxUsageCount(c.maxUsageCount !== null ? String(c.maxUsageCount) : '')
    setIsActive(c.isActive)
    setError(null); setNotice(null)
  }

  async function saveCoupon(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest<Coupon>(
        editingId === null ? '/api/admin/coupons' : `/api/admin/coupons/${editingId}`,
        {
          method: editingId === null ? 'POST' : 'PUT',
          body: JSON.stringify({
            id: editingId ?? 0,
            code: code.trim().toUpperCase(),
            discountType,
            discountValue: Number(discountValue),
            minOrderAmount: minOrderAmount ? Number(minOrderAmount) : null,
            expiryDate: expiryDate || null,
            maxUsageCount: maxUsageCount ? Number(maxUsageCount) : null,
            isActive,
          }),
        },
        csrfToken,
      )
      setNotice(editingId === null ? 'Coupon created.' : 'Coupon updated.')
      resetForm(); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save coupon.')
    } finally { setSaving(false) }
  }

  async function deleteCoupon(c: Coupon) {
    if (!csrfToken || !window.confirm(`Delete coupon “${c.code}”?`)) return
    try {
      await apiRequest<void>(`/api/admin/coupons/${c.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Coupon deleted.'); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete coupon.')
    }
  }

  return (
    <AdminModuleShell activeModule="Coupons" title="Discount coupons" eyebrow="PROMOTIONS" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar">
            <h2>{coupons.length} coupons</h2>
            <button className="secondary-button" type="button" onClick={resetForm}>New coupon</button>
          </div>
          {loading ? <p className="empty-state">Loading coupons…</p> : coupons.length === 0 ? <p className="empty-state">No coupons created.</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Code</th><th>Discount</th><th>Min order</th><th>Usage</th><th>Expiry</th><th>Status</th><th /></tr></thead>
                <tbody>
                  {coupons.map((c) => (
                    <tr key={c.id}>
                      <td><strong>{c.code}</strong></td>
                      <td>{c.discountType === 'Percentage' ? `${c.discountValue}%` : currency.format(c.discountValue)}</td>
                      <td>{c.minOrderAmount !== null ? currency.format(c.minOrderAmount) : '—'}</td>
                      <td>{c.usageCount}{c.maxUsageCount !== null ? ` / ${c.maxUsageCount}` : ''}</td>
                      <td>{formatDate(c.expiryDate)}</td>
                      <td><span className={`badge ${c.isActive ? 'success' : ''}`}>{c.isActive ? 'Active' : 'Inactive'}</span></td>
                      <td className="row-actions">
                        <button className="text-button" type="button" onClick={() => startEdit(c)}>Edit</button>
                        <button className="text-button danger-text" type="button" onClick={() => void deleteCoupon(c)}>Delete</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <form className="panel admin-panel admin-form" onSubmit={(e) => void saveCoupon(e)}>
          <div className="panel-heading"><div><span className="eyebrow">{editingId === null ? 'NEW ENTRY' : `EDITING #${editingId}`}</span><h2>{editingId === null ? 'Create coupon' : 'Edit coupon'}</h2></div></div>
          <label>Coupon code<input required maxLength={40} value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} /></label>
          <div className="admin-form-grid">
            <label>Type<select value={discountType} onChange={(e) => setDiscountType(e.target.value === 'FixedAmount' ? 'FixedAmount' : 'Percentage')}><option value="Percentage">Percentage (%)</option><option value="FixedAmount">Fixed amount (₹)</option></select></label>
            <label>Value<input type="number" step="0.01" min="0.01" required value={discountValue} onChange={(e) => setDiscountValue(e.target.value)} /></label>
          </div>
          <div className="admin-form-grid">
            <label>Min order amount<input type="number" step="0.01" min="0" value={minOrderAmount} onChange={(e) => setMinOrderAmount(e.target.value)} /></label>
            <label>Max usage count<input type="number" min="1" value={maxUsageCount} onChange={(e) => setMaxUsageCount(e.target.value)} /></label>
          </div>
          <label>Expiry date<input type="date" value={expiryDate} onChange={(e) => setExpiryDate(e.target.value)} /></label>
          <label className="admin-check-label"><input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} /> Active</label>
          <div className="category-editor-actions">
            <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : editingId === null ? 'Create coupon' : 'Save changes'}</button>
            {editingId !== null && <button className="secondary-button" type="button" onClick={resetForm}>Cancel</button>}
          </div>
        </form>
      </div>
    </AdminModuleShell>
  )
}
