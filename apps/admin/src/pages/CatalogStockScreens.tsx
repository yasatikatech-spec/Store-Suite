import { useEffect, useState, type FormEvent } from 'react'
import { apiRequest, currency, formatDate, generateSkuFromName } from '../api'
import { AdminModuleShell } from '../components/AdminModuleShell'
import { MultiPhotoPicker } from '../components/MultiPhotoPicker'
import { ProductAutocomplete, ProductBatchAutocomplete } from '../components/ProductBatchAutocomplete'
import { ProductBulkQrModal, ProductQrModal, type ProductQrTarget } from '../components/ProductQrModal'
import { isStaffOnly, type ScreenProps } from '../types'

type ProductImage = { url: string; description?: string | null }
type ProductAttrVal = { productAttributeId: number; attributeName?: string; value: string }

type ProductItem = {
  id: number
  sku: string
  barcode: string | null
  name: string
  description: string | null
  categoryId: number
  categoryName: string
  productTypeId: number
  productTypeName: string
  reorderLevel: number
  gstRate: number
  hsnCode: string | null
  isActive: boolean
  quantityInStock: number
  isBelowReorderLevel: boolean
  isMarkedOutOfStock: boolean
  isOutOfStock: boolean
  images: ProductImage[]
  storefrontPrice: number | null
  compareAtPrice: number | null
  isPublishedOnline: boolean
  isFeatured: boolean
  attributeValues: ProductAttrVal[]
}

type PagedProducts = {
  items: ProductItem[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

type ProductLookups = {
  categories: { id: number; name: string; productTypeId: number; isActive: boolean }[]
  productTypes: {
    id: number
    name: string
    tracksSerial?: boolean
    attributes: {
      id: number
      attributeId?: number | null
      name: string
      dataType: string
      isRequired: boolean
      isVariant?: boolean
      defaultValue: string | null
      values?: { id: number; value: string; sortOrder: number }[]
    }[]
  }[]
}

type ProductBatch = {
  id: number
  productItemId: number
  productItemSku: string
  productItemName: string
  productTypeName: string
  imageUrl: string | null
  batchNumber: string
  quantityPurchased: number
  quantityRemaining: number
  costPrice: number
  deliveryCharge: number
  otherCharge: number
  unitPrice: number
  purchaseDate: string
}

type StockCorrection = {
  id: number
  productBatchId: number
  productItemId: number
  productItemSku: string
  productItemName: string
  batchNumber: string
  correctionDate: string
  quantityDelta: number
  reason: string
  quantityAfter: number
}

type ComboItem = {
  id?: number
  productItemId: number
  productName?: string
  quantity: number
  standaloneUnitPrice?: number
  alternatives?: { productItemId: number; productName?: string; priceAdjustment: number }[]
}

type ProductCombo = {
  id: number
  name: string
  description: string | null
  imageUrl: string | null
  comboPrice: number
  isActive: boolean
  displayOrder: number
  standaloneTotal: number
  savings: number
  items: ComboItem[]
}

export function ProductsScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const hasOnlineStore = ['OnlineStore', 'Banners', 'Combos', 'Coupons', 'Reviews', 'FeedbackPhotos', 'StockAlerts'].some((m) =>
    session.modules.includes(m),
  )
  const [data, setData] = useState<PagedProducts | null>(null)
  const [lookups, setLookups] = useState<ProductLookups | null>(null)
  const [search, setSearch] = useState('')
  const [searchInput, setSearchInput] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [stockFilter, setStockFilter] = useState('')
  const [page, setPage] = useState(1)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  const [editingId, setEditingId] = useState<number | null>(null)
  const [showEditor, setShowEditor] = useState(false)
  const [qrProduct, setQrProduct] = useState<ProductQrTarget | null>(null)
  const [viewingProduct, setViewingProduct] = useState<ProductItem | null>(null)
  const [bulkQrProducts, setBulkQrProducts] = useState<ProductQrTarget[] | null>(null)
  const [variantInputs, setVariantInputs] = useState<Record<number, string>>({})
  const [sku, setSku] = useState('')
  const [skuManual, setSkuManual] = useState(false)
  const [barcode, setBarcode] = useState('')
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [formCategoryId, setFormCategoryId] = useState('')
  const [formProductTypeId, setFormProductTypeId] = useState('')
  const [reorderLevel, setReorderLevel] = useState('5')
  const [gstRate, setGstRate] = useState('0')
  const [hsnCode, setHsnCode] = useState('')
  const [storefrontPrice, setStorefrontPrice] = useState('')
  const [compareAtPrice, setCompareAtPrice] = useState('')
  const [isActive, setIsActive] = useState(true)
  const [isPublishedOnline, setIsPublishedOnline] = useState(true)
  const [isFeatured, setIsFeatured] = useState(false)
  const [isMarkedOutOfStock, setIsMarkedOutOfStock] = useState(false)
  const [existingImages, setExistingImages] = useState<ProductImage[]>([])
  const [imageFiles, setImageFiles] = useState<File[]>([])
  const [attrValues, setAttrValues] = useState<Record<number, string>>({})
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    const query = new URLSearchParams({ page: String(page), pageSize: '25' })
    if (search) query.set('search', search)
    if (categoryId) query.set('categoryId', categoryId)
    if (stockFilter) query.set('stockFilter', stockFilter)
    apiRequest<PagedProducts>(`/api/admin/products?${query}`, { signal: controller.signal })
      .then(setData)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load products.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [page, search, categoryId, stockFilter, refreshKey])

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<ProductLookups>('/api/admin/products/lookups', { signal: controller.signal })
      .then(setLookups)
      .catch(() => {})
    return () => controller.abort()
  }, [])

  function openNew() {
    setEditingId(null); setSku(''); setSkuManual(false); setBarcode(''); setName(''); setDescription('')
    setFormCategoryId(''); setFormProductTypeId(''); setReorderLevel('5'); setGstRate('0'); setHsnCode('')
    setStorefrontPrice(''); setCompareAtPrice('')
    setIsActive(true); setIsPublishedOnline(true); setIsFeatured(false); setIsMarkedOutOfStock(false)
    setExistingImages([]); setImageFiles([]); setAttrValues({}); setVariantInputs({})
    setShowEditor(true); setError(null); setNotice(null)
  }

  function openEdit(p: ProductItem) {
    setEditingId(p.id); setSku(p.sku); setSkuManual(true); setBarcode(p.barcode ?? ''); setName(p.name); setDescription(p.description ?? '')
    setFormCategoryId(String(p.categoryId)); setFormProductTypeId(String(p.productTypeId))
    setReorderLevel(String(p.reorderLevel)); setGstRate(String(p.gstRate ?? 0)); setHsnCode(p.hsnCode ?? '')
    setStorefrontPrice(p.storefrontPrice !== null ? String(p.storefrontPrice) : '')
    setCompareAtPrice(p.compareAtPrice !== null ? String(p.compareAtPrice) : '')
    setIsActive(p.isActive); setIsPublishedOnline(p.isPublishedOnline); setIsFeatured(p.isFeatured)
    setIsMarkedOutOfStock(p.isMarkedOutOfStock); setExistingImages(p.images); setImageFiles([])
    const map: Record<number, string> = {}
    for (const av of p.attributeValues ?? []) map[av.productAttributeId] = av.value
    setAttrValues(map)
    setVariantInputs({})
    setShowEditor(true); setError(null); setNotice(null)
  }

  async function saveProduct(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)

    const body = new FormData()
    body.set('Sku', sku)
    if (barcode.trim()) body.set('Barcode', barcode.trim())
    body.set('Name', name)
    body.set('Description', description)
    body.set('CategoryId', formCategoryId)
    body.set('ProductTypeId', formProductTypeId)
    body.set('ReorderLevel', reorderLevel || '0')
    body.set('GstRate', gstRate || '0')
    if (hsnCode.trim()) body.set('HsnCode', hsnCode.trim())
    if (storefrontPrice) body.set('StorefrontPrice', storefrontPrice)
    if (compareAtPrice) body.set('CompareAtPrice', compareAtPrice)
    body.set('IsActive', String(isActive))
    body.set('IsPublishedOnline', String(isPublishedOnline))
    body.set('IsFeatured', String(isFeatured))
    body.set('IsMarkedOutOfStock', String(isMarkedOutOfStock))
    body.set('ExistingImagesJson', JSON.stringify(existingImages))

    const activeType = lookups?.productTypes.find((t) => t.id === Number(formProductTypeId))
    const variantAxes = (activeType?.attributes ?? [])
      .filter((a) => a.isVariant)
      .map((a) => ({
        attr: a,
        values: (variantInputs[a.id] ?? '').split(',').map((v) => v.trim()).filter(Boolean),
      }))
      .filter((x) => x.values.length > 0)

    if (variantAxes.length > 0) {
      let combos: { label: string; attrs: Record<number, string> }[] = [{ label: '', attrs: {} }]
      for (const axis of variantAxes) {
        const next: { label: string; attrs: Record<number, string> }[] = []
        for (const base of combos) {
          for (const val of axis.values) {
            next.push({
              label: base.label ? `${base.label} / ${val}` : val,
              attrs: { ...base.attrs, [axis.attr.id]: val },
            })
          }
        }
        combos = next
      }

      if (combos.length > 50) {
        setError('Too many variant combinations (max 50 at once).')
        setSaving(false)
        return
      }

      try {
        const groupRes = await apiRequest<{
          id: number
          name: string
          variants: { id: number; sku: string; barcode: string | null; variantName: string; storefrontPrice: number | null }[]
        }>('/api/admin/products/groups', {
          method: 'POST',
          body: JSON.stringify({
            id: 0,
            name: name.trim(),
            description: description || null,
            categoryId: Number(formCategoryId),
            productTypeId: Number(formProductTypeId),
            gstRate: Number(gstRate) || 0,
            hsnCode: hsnCode.trim() || null,
            isActive,
            isPublishedOnline,
            isFeatured,
            variants: combos.map((combo, idx) => {
              const variantFullName = `${name.trim()} - ${combo.label}`
              return {
                id: 0,
                sku: generateSkuFromName(variantFullName),
                barcode: null,
                variantName: combo.label,
                reorderLevel: Number(reorderLevel) || 0,
                costPrice: 0,
                sellingPrice: storefrontPrice ? Number(storefrontPrice) : 0,
                storefrontPrice: storefrontPrice ? Number(storefrontPrice) : null,
                compareAtPrice: compareAtPrice ? Number(compareAtPrice) : null,
                isDefault: idx === 0,
                isActive,
                isMarkedOutOfStock,
                attributeValues: (activeType?.attributes ?? [])
                  .filter((a) => a.attributeId && (combo.attrs[a.id] ?? attrValues[a.id]))
                  .map((a) => {
                    const valText = (combo.attrs[a.id] ?? attrValues[a.id] ?? '').trim()
                    const matchedVal = a.values?.find((v) => v.value.toLowerCase() === valText.toLowerCase())
                    return {
                      attributeId: a.attributeId!,
                      attributeName: a.name,
                      attributeValueId: matchedVal?.id ?? null,
                      value: valText,
                    }
                  }),
              }
            }),
          }),
        }, csrfToken)

        const qrTargets: ProductQrTarget[] = (groupRes.variants ?? []).map((v) => ({
          id: v.id,
          name: `${groupRes.name} - ${v.variantName}`,
          sku: v.sku,
          barcode: v.barcode,
          storefrontPrice: v.storefrontPrice,
        }))
        setNotice(`Created "${groupRes.name}" with ${qrTargets.length} variants and QR codes.`)
        setShowEditor(false); setLoading(true); setRefreshKey((k) => k + 1)
        setBulkQrProducts(qrTargets)
      } catch (err) {
        setError(err instanceof Error ? err.message : 'Failed to create product variants.')
      } finally { setSaving(false) }
      return
    }

    const attrsPayload = (activeType?.attributes ?? []).map((a) => ({
      productAttributeId: a.id,
      value: a.dataType === 'Dropdown' ? (attrValues[a.id] ?? '') : (attrValues[a.id] ?? a.defaultValue ?? ''),
    })).filter((a) => a.value !== '')
    body.set('AttributesJson', JSON.stringify(attrsPayload))
    for (const file of imageFiles) body.append('ImageFiles', file)

    try {
      const saved = await apiRequest<ProductItem>(
        editingId === null ? '/api/admin/products' : `/api/admin/products/${editingId}`,
        { method: editingId === null ? 'POST' : 'PUT', body },
        csrfToken,
      )
      setNotice(editingId === null ? 'Product created with QR code.' : 'Product updated.')
      setShowEditor(false); setLoading(true); setRefreshKey((k) => k + 1)
      if (editingId === null && saved) {
        setQrProduct(saved)
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save product.')
    } finally { setSaving(false) }
  }

  async function deleteProduct(p: ProductItem) {
    if (!csrfToken || !window.confirm(`Delete “${p.name}”?`)) return
    try {
      await apiRequest<void>(`/api/admin/products/${p.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Product deleted.'); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete product.')
    }
  }

  const selectedType = lookups?.productTypes.find((t) => t.id === Number(formProductTypeId))

  return (
    <AdminModuleShell
      activeModule="Products"
      title="Products & catalog"
      eyebrow="CATALOG & STOCK"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={<button className="primary-button" type="button" style={{ padding: '0 16px' }} onClick={openNew}>+ New product</button>}
    >
      {!(showEditor || viewingProduct || qrProduct) && error && (
        <p className="notice error-notice" role="alert">{error}</p>
      )}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}

      <section className="panel admin-panel">
        <div className="admin-toolbar">
          <form className="admin-filters" onSubmit={(e) => { e.preventDefault(); setPage(1); setSearch(searchInput.trim()); setLoading(true) }}>
            <input placeholder="Search SKU or name…" value={searchInput} onChange={(e) => setSearchInput(e.target.value)} />
            <select value={categoryId} onChange={(e) => { setCategoryId(e.target.value); setPage(1); setLoading(true) }}>
              <option value="">All categories</option>
              {lookups?.categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
            <select value={stockFilter} onChange={(e) => { setStockFilter(e.target.value); setPage(1); setLoading(true) }}>
              <option value="">All stock levels</option>
              <option value="low">Low stock</option>
              <option value="out">Out of stock</option>
              <option value="in">In stock</option>
            </select>
            <button className="secondary-button" type="submit">Filter</button>
          </form>
          <span className="date-label">{data?.totalCount ?? 0} products</span>
        </div>

        {loading ? <p className="empty-state">Loading products…</p> : !data?.items.length ? <p className="empty-state">No products match.</p> : (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Product</th><th>Category</th><th>Stock</th>{hasOnlineStore && <th>Storefront Price</th>}<th>Status</th><th /></tr></thead>
                <tbody>
                  {data.items.map((p) => (
                    <tr key={p.id}>
                      <td>
                        <div style={{ display: 'flex', alignItems: 'center', gap: '10px' }}>
                          {p.images[0]?.url ? <img className="thumb-sm" src={p.images[0].url} alt={p.name} /> : <div className="thumb-sm" />}
                          <div><strong>{p.name}</strong><small>{p.sku} · {p.productTypeName}</small></div>
                        </div>
                      </td>
                      <td>{p.categoryName}</td>
                      <td>
                        <span className={`badge ${p.quantityInStock <= 0 ? 'danger' : p.isBelowReorderLevel ? 'warn' : 'success'}`}>
                          {p.quantityInStock} in stock
                        </span>
                      </td>
                      {hasOnlineStore && (
                        <td>
                          {p.storefrontPrice !== null ? currency.format(p.storefrontPrice) : '—'}
                          {p.compareAtPrice !== null && <small>MRP {currency.format(p.compareAtPrice)}</small>}
                        </td>
                      )}
                      <td>
                        <span className={`badge ${p.isActive ? 'success' : ''}`}>{p.isActive ? 'Active' : 'Inactive'}</span>{' '}
                        {hasOnlineStore && p.isPublishedOnline && <span className="badge info">Online</span>}{' '}
                        {p.isMarkedOutOfStock && <span className="badge danger">OOS Flag</span>}
                      </td>
                      <td className="row-actions">
                        <button className="text-button" type="button" onClick={() => setViewingProduct(p)}>View</button>
                        <button className="text-button" type="button" onClick={() => setQrProduct(p)}>QR Code</button>
                        <button className="text-button" type="button" onClick={() => openEdit(p)}>Edit</button>
                        <button className="text-button danger-text" type="button" onClick={() => void deleteProduct(p)}>Delete</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {data.totalPages > 1 && (
              <nav className="category-pagination">
                <button className="secondary-button" type="button" disabled={page <= 1} onClick={() => { setPage((p) => p - 1); setLoading(true) }}>Previous</button>
                <span>Page {page} of {data.totalPages}</span>
                <button className="secondary-button" type="button" disabled={page >= data.totalPages} onClick={() => { setPage((p) => p + 1); setLoading(true) }}>Next</button>
              </nav>
            )}
          </>
        )}
      </section>

      {showEditor && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <form className="modal-card admin-form" onSubmit={(e) => void saveProduct(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">{editingId === null ? 'NEW PRODUCT' : `EDIT #${editingId}`}</span><h2>{editingId === null ? 'Create product' : 'Edit product'}</h2></div>
              <button className="text-button" type="button" onClick={() => { setShowEditor(false); setError(null) }}>Close ✕</button>
            </div>
            {error && <p className="notice error-notice" role="alert">{error}</p>}
            <div className="admin-form-grid">
              <label>Name<input required value={name} onChange={(e) => {
                const nextName = e.target.value
                setName(nextName)
                if (editingId === null && !skuManual) {
                  setSku(nextName.trim() ? generateSkuFromName(nextName) : '')
                }
              }} /></label>
              <label>SKU
                <div style={{ display: 'flex', gap: '6px' }}>
                  <input maxLength={50} placeholder="Auto-generated from name" value={sku} onChange={(e) => { setSku(e.target.value); setSkuManual(Boolean(e.target.value.trim())) }} />
                  {editingId === null && (
                    <button className="secondary-button" type="button" title="Generate new SKU" onClick={() => { setSku(generateSkuFromName(name)); setSkuManual(false) }}>↻</button>
                  )}
                </div>
              </label>
              {session.gstEnabled && (
                <>
                  <label>GST Rate (%)
                    <select value={gstRate} onChange={(e) => setGstRate(e.target.value)}>
                      <option value="0">0%</option>
                      <option value="5">5%</option>
                      <option value="12">12%</option>
                      <option value="18">18%</option>
                      <option value="28">28%</option>
                    </select>
                  </label>
                  <label>HSN Code (optional)<input maxLength={20} placeholder="e.g. 6109" value={hsnCode} onChange={(e) => setHsnCode(e.target.value)} /></label>
                </>
              )}
              <label>Product type
                <select required value={formProductTypeId} onChange={(e) => setFormProductTypeId(e.target.value)}>
                  <option value="">Select type</option>
                  {lookups?.productTypes.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
                </select>
              </label>
              <label>Category
                <select required value={formCategoryId} onChange={(e) => setFormCategoryId(e.target.value)}>
                  <option value="">Select category</option>
                  {lookups?.categories
                    .filter((c) => !formProductTypeId || c.productTypeId === Number(formProductTypeId))
                    .map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>
              </label>
              {hasOnlineStore && (
                <>
                  <label>Storefront price (₹)<input type="number" step="0.01" value={storefrontPrice} onChange={(e) => setStorefrontPrice(e.target.value)} /></label>
                  <label>Compare at price / MRP (₹)<input type="number" step="0.01" value={compareAtPrice} onChange={(e) => setCompareAtPrice(e.target.value)} /></label>
                </>
              )}
              <label>Reorder level<input type="number" min="0" value={reorderLevel} onChange={(e) => setReorderLevel(e.target.value)} /></label>
            </div>
            <label>Description<textarea rows={2} value={description} onChange={(e) => setDescription(e.target.value)} /></label>

            {selectedType && selectedType.attributes.length > 0 && (
              <div className="admin-stack" style={{ gap: '8px' }}>
                <strong style={{ fontSize: '0.6875rem', color: '#536174' }}>Attributes ({selectedType.name})</strong>
                <div className="admin-form-grid">
                  {selectedType.attributes.map((attr) => {
                    const hasVariantValues = editingId === null && attr.isVariant && (variantInputs[attr.id] ?? '').trim().length > 0
                    if (attr.dataType === 'Dropdown') {
                      const options = (attr.defaultValue ?? '').split(',').map((o) => o.trim()).filter(Boolean)
                      return (
                        <label key={attr.id}>
                          {attr.name}
                          <select
                            required={attr.isRequired && !hasVariantValues}
                            value={attrValues[attr.id] ?? ''}
                            onChange={(e) => setAttrValues((curr) => ({ ...curr, [attr.id]: e.target.value }))}
                          >
                            <option value="">Select {attr.name}…</option>
                            {options.map((opt) => <option key={opt} value={opt}>{opt}</option>)}
                          </select>
                        </label>
                      )
                    }
                    return (
                      <label key={attr.id}>
                        {attr.name}
                        <input
                          required={attr.isRequired && !hasVariantValues}
                          type={attr.dataType === 'Number' ? 'number' : attr.dataType === 'Date' ? 'date' : 'text'}
                          value={attrValues[attr.id] ?? attr.defaultValue ?? ''}
                          onChange={(e) => setAttrValues((curr) => ({ ...curr, [attr.id]: e.target.value }))}
                        />
                      </label>
                    )
                  })}
                </div>
              </div>
            )}

            {selectedType && selectedType.attributes.some((a) => a.isVariant) && (
              <div className="admin-stack" style={{ gap: '8px', padding: '12px', border: '1px solid #e4e9f0', borderRadius: '6px', background: '#f8fafc' }}>
                <strong style={{ fontSize: '0.75rem', color: '#26364b' }}>Generate variants with QR codes (optional)</strong>
                <small style={{ color: '#6e7c8e' }}>Select or enter comma-separated values for any variant attribute (e.g. Size: S, M, L or 6, 7, 8) to create all variants in one click.</small>
                {selectedType.attributes.filter((a) => a.isVariant).map((attr) => {
                  const currentList = (variantInputs[attr.id] ?? '').split(',').map((v) => v.trim()).filter(Boolean)
                  const attrRaw = (attrValues[attr.id] ?? '').trim()
                  const hasCommaInSingle = attrRaw.includes(',')
                  const presetOptions = attr.values && attr.values.length > 0
                    ? attr.values.map((v) => v.value)
                    : (attr.defaultValue ?? '').split(',').map((o) => o.trim()).filter(Boolean)
                  return (
                    <div key={attr.id} className="admin-stack" style={{ gap: '6px' }}>
                      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '8px' }}>
                        <span style={{ fontSize: '0.75rem', fontWeight: 600, color: '#435165' }}>{attr.name} variants</span>
                        {hasCommaInSingle && currentList.length === 0 && (
                          <button
                            type="button"
                            className="text-button"
                            onClick={() => setVariantInputs((curr) => ({ ...curr, [attr.id]: attrRaw }))}
                          >
                            Use “{attrRaw}”
                          </button>
                        )}
                      </div>
                      {presetOptions.length > 0 && (
                        <div className="row-actions" style={{ flexWrap: 'wrap', gap: '8px' }}>
                          {presetOptions.map((opt) => {
                            const checked = currentList.includes(opt)
                            return (
                              <label key={opt} className="admin-check-label" style={{ fontSize: '0.8125rem' }}>
                                <input
                                  type="checkbox"
                                  checked={checked}
                                  onChange={(e) => {
                                    const next = e.target.checked
                                      ? [...currentList, opt]
                                      : currentList.filter((x) => x !== opt)
                                    setVariantInputs((curr) => ({ ...curr, [attr.id]: next.join(', ') }))
                                  }}
                                />
                                {opt}
                              </label>
                            )
                          })}
                        </div>
                      )}
                      <input
                        placeholder={`Comma-separated ${attr.name} values (e.g. S, M, L, XL)`}
                        value={variantInputs[attr.id] ?? ''}
                        onChange={(e) => setVariantInputs((curr) => ({ ...curr, [attr.id]: e.target.value }))}
                      />
                    </div>
                  )
                })}
              </div>
            )}

            <div className="row-actions">
              <label className="admin-check-label"><input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} /> Active</label>
              {hasOnlineStore && (
                <>
                  <label className="admin-check-label"><input type="checkbox" checked={isPublishedOnline} onChange={(e) => setIsPublishedOnline(e.target.checked)} /> Published online</label>
                  <label className="admin-check-label"><input type="checkbox" checked={isFeatured} onChange={(e) => setIsFeatured(e.target.checked)} /> Bestseller</label>
                </>
              )}
              <label className="admin-check-label"><input type="checkbox" checked={isMarkedOutOfStock} onChange={(e) => setIsMarkedOutOfStock(e.target.checked)} /> Mark Out of Stock</label>
            </div>

            <MultiPhotoPicker
              existingImages={existingImages}
              onRemoveExisting={(i) => setExistingImages((curr) => curr.filter((_, idx) => idx !== i))}
              files={imageFiles}
              onAddFiles={(chosen) => setImageFiles((curr) => [...curr, ...chosen])}
              onRemoveFile={(i) => setImageFiles((curr) => curr.filter((_, idx) => idx !== i))}
            />

            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save product'}</button>
              <button className="secondary-button" type="button" onClick={() => { setShowEditor(false); setError(null) }}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {viewingProduct && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <div className="modal-card admin-stack" style={{ maxWidth: '620px' }}>
            <div className="panel-heading">
              <div>
                <span className="eyebrow">PRODUCT DETAILS</span>
                <h2>{viewingProduct.name}</h2>
                <small style={{ color: '#6e7c8e' }}>SKU: {viewingProduct.sku}{viewingProduct.barcode ? ` · Barcode/QR: ${viewingProduct.barcode}` : ''}</small>
              </div>
              <button className="text-button" type="button" onClick={() => setViewingProduct(null)}>Close ✕</button>
            </div>
            <div className="kpi-strip">
              <div className="kpi-box"><span>Category</span><strong>{viewingProduct.categoryName}</strong></div>
              <div className="kpi-box"><span>Product type</span><strong>{viewingProduct.productTypeName}</strong></div>
              <div className="kpi-box"><span>Stock</span><strong>{viewingProduct.quantityInStock}</strong></div>
              <div className="kpi-box"><span>Status</span><strong>{viewingProduct.isMarkedOutOfStock ? 'Out of Stock' : viewingProduct.isActive ? 'Active' : 'Inactive'}</strong></div>
            </div>
            {(session.gstEnabled || hasOnlineStore) && (
              <div className="admin-form-grid">
                {session.gstEnabled && (
                  <>
                    <div><small style={{ color: '#6e7c8e' }}>GST Rate</small><div><strong>{viewingProduct.gstRate ?? 0}%</strong></div></div>
                    <div><small style={{ color: '#6e7c8e' }}>HSN Code</small><div><strong>{viewingProduct.hsnCode || '—'}</strong></div></div>
                  </>
                )}
                {hasOnlineStore && (
                  <>
                    <div><small style={{ color: '#6e7c8e' }}>Storefront Price</small><div><strong>{viewingProduct.storefrontPrice !== null ? currency.format(viewingProduct.storefrontPrice) : '—'}</strong></div></div>
                    <div><small style={{ color: '#6e7c8e' }}>Compare at Price</small><div><strong>{viewingProduct.compareAtPrice !== null ? currency.format(viewingProduct.compareAtPrice) : '—'}</strong></div></div>
                  </>
                )}
              </div>
            )}
            {viewingProduct.description && (
              <div>
                <small style={{ color: '#6e7c8e' }}>Description</small>
                <p style={{ margin: '4px 0 0', color: '#354357' }}>{viewingProduct.description}</p>
              </div>
            )}
            {viewingProduct.attributeValues && viewingProduct.attributeValues.length > 0 && (
              <div>
                <small style={{ color: '#6e7c8e', display: 'block', marginBottom: '6px' }}>Attributes</small>
                <div className="admin-form-grid">
                  {viewingProduct.attributeValues.map((av) => (
                    <div key={av.productAttributeId} style={{ padding: '8px 10px', border: '1px solid #e8ebef', borderRadius: '6px', background: '#fafbfd' }}>
                      <small style={{ color: '#6e7c8e' }}>{av.attributeName || `Attribute #${av.productAttributeId}`}</small>
                      <div style={{ fontWeight: 600, color: '#242d3a' }}>{av.value}</div>
                    </div>
                  ))}
                </div>
              </div>
            )}
            {viewingProduct.images.length > 0 && (
              <div className="row-actions" style={{ flexWrap: 'wrap' }}>
                {viewingProduct.images.map((img) => (
                  <img key={img.url} className="thumb-sm" style={{ width: '72px', height: '72px' }} src={img.url} alt={viewingProduct.name} />
                ))}
              </div>
            )}
            <div className="category-editor-actions">
              <button className="primary-button" type="button" onClick={() => { const p = viewingProduct; setViewingProduct(null); openEdit(p) }}>Edit product</button>
              <button className="secondary-button" type="button" onClick={() => { const p = viewingProduct; setViewingProduct(null); setQrProduct(p) }}>QR Code</button>
              <button className="secondary-button" type="button" onClick={() => setViewingProduct(null)}>Close</button>
            </div>
          </div>
        </div>
      )}

      {qrProduct && (
        <ProductQrModal product={qrProduct} onClose={() => setQrProduct(null)} />
      )}
      {bulkQrProducts && (
        <ProductBulkQrModal products={bulkQrProducts} onClose={() => setBulkQrProducts(null)} />
      )}
    </AdminModuleShell>
  )
}

export function BatchesScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const staffOnly = isStaffOnly(session)
  const [batches, setBatches] = useState<ProductBatch[]>([])
  const [search, setSearch] = useState('')
  const [editing, setEditing] = useState<ProductBatch | null>(null)
  const [sellingPrice, setSellingPrice] = useState('')
  const [deliveryCharge, setDeliveryCharge] = useState('')
  const [otherCharge, setOtherCharge] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<ProductBatch[]>('/api/admin/batches', { signal: controller.signal })
      .then(setBatches)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load batches.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  function startEdit(b: ProductBatch) {
    setEditing(b)
    setSellingPrice(String(b.unitPrice))
    setDeliveryCharge(String(b.deliveryCharge))
    setOtherCharge(String(b.otherCharge))
  }

  async function savePricing(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !editing) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest(`/api/admin/batches/${editing.id}/pricing`, {
        method: 'PUT',
        body: JSON.stringify({
          sellingPrice: Number(sellingPrice),
          deliveryCharge: Number(deliveryCharge),
          otherCharge: Number(otherCharge),
        }),
      }, csrfToken)
      setNotice(`Updated pricing for batch ${editing.batchNumber}.`)
      setEditing(null); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update batch pricing.')
    } finally { setSaving(false) }
  }

  const filtered = batches.filter((b) =>
    !search || b.productItemName.toLowerCase().includes(search.toLowerCase()) || b.batchNumber.toLowerCase().includes(search.toLowerCase()) || b.productItemSku.toLowerCase().includes(search.toLowerCase()),
  )

  return (
    <AdminModuleShell activeModule="Batches" title="Product batches" eyebrow="INVENTORY LOTS" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar">
            <div className="admin-filters"><input placeholder="Filter by product, SKU, or batch…" value={search} onChange={(e) => setSearch(e.target.value)} /></div>
            <span className="date-label">{filtered.length} batches</span>
          </div>
          {loading ? <p className="empty-state">Loading batches…</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Product</th><th>Batch</th><th>Qty (Rem / Pur)</th>{!staffOnly && <th>Cost</th>}<th>Selling</th><th>Date</th><th /></tr></thead>
                <tbody>
                  {filtered.map((b) => (
                    <tr key={b.id}>
                      <td><strong>{b.productItemName}</strong><small>{b.productItemSku}</small></td>
                      <td>{b.batchNumber}</td>
                      <td><span className={`badge ${b.quantityRemaining > 0 ? 'success' : ''}`}>{b.quantityRemaining}</span> / {b.quantityPurchased}</td>
                      {!staffOnly && <td>{currency.format(b.costPrice)}</td>}
                      <td>{currency.format(b.unitPrice)}</td>
                      <td>{formatDate(b.purchaseDate)}</td>
                      <td><button className="text-button" type="button" onClick={() => startEdit(b)}>Pricing</button></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <form className="panel admin-panel admin-form" onSubmit={(e) => void savePricing(e)}>
          <div className="panel-heading"><div><span className="eyebrow">BATCH PRICING</span><h2>{editing ? editing.batchNumber : 'Select a batch'}</h2></div></div>
          {editing ? (
            <>
              <p style={{ fontSize: '0.75rem', color: '#536174', margin: 0 }}>{editing.productItemName} (Cost: {currency.format(editing.costPrice)})</p>
              <label>Selling price (₹)<input type="number" step="0.01" required value={sellingPrice} onChange={(e) => setSellingPrice(e.target.value)} /></label>
              <label>Delivery charge (₹)<input type="number" step="0.01" required value={deliveryCharge} onChange={(e) => setDeliveryCharge(e.target.value)} /></label>
              <label>Other charge (₹)<input type="number" step="0.01" required value={otherCharge} onChange={(e) => setOtherCharge(e.target.value)} /></label>
              <div className="category-editor-actions">
                <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save pricing'}</button>
                <button className="secondary-button" type="button" onClick={() => setEditing(null)}>Cancel</button>
              </div>
            </>
          ) : <p className="empty-state">Click “Pricing” on a batch to adjust its selling price and charges.</p>}
        </form>
      </div>
    </AdminModuleShell>
  )
}

export function StockCorrectionsScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [corrections, setCorrections] = useState<StockCorrection[]>([])
  const [batches, setBatches] = useState<ProductBatch[]>([])
  const [batchId, setBatchId] = useState('')
  const [direction, setDirection] = useState<'increase' | 'decrease'>('decrease')
  const [qty, setQty] = useState('1')
  const [reason, setReason] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ corrections: StockCorrection[]; batches: ProductBatch[] }>('/api/admin/stock-corrections', { signal: controller.signal })
      .then((res) => { setCorrections(res.corrections); setBatches(res.batches) })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load stock corrections.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  async function submit(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    if (!batchId) {
      setError('Select a product batch.')
      return
    }
    setSaving(true); setError(null); setNotice(null)
    const magnitude = Math.abs(Number(qty))
    const delta = direction === 'decrease' ? -magnitude : magnitude
    try {
      await apiRequest('/api/admin/stock-corrections', {
        method: 'POST',
        body: JSON.stringify({ productBatchId: Number(batchId), quantityDelta: delta, reason, correctionDate: new Date().toISOString() }),
      }, csrfToken)
      setNotice('Stock correction recorded.'); setQty('1'); setReason(''); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to record stock correction.')
    } finally { setSaving(false) }
  }

  return (
    <AdminModuleShell activeModule="StockCorrections" title="Stock corrections" eyebrow="INVENTORY ADJUSTMENTS" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar"><h2>Correction history ({corrections.length})</h2></div>
          {loading ? <p className="empty-state">Loading history…</p> : corrections.length === 0 ? <p className="empty-state">No corrections recorded.</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Date</th><th>Product / Batch</th><th>Delta</th><th>After</th><th>Reason</th></tr></thead>
                <tbody>
                  {corrections.map((c) => (
                    <tr key={c.id}>
                      <td>{formatDate(c.correctionDate)}</td>
                      <td><strong>{c.productItemName}</strong><small>{c.batchNumber}</small></td>
                      <td><span className={`badge ${c.quantityDelta >= 0 ? 'success' : 'danger'}`}>{c.quantityDelta > 0 ? `+${c.quantityDelta}` : c.quantityDelta}</span></td>
                      <td>{c.quantityAfter}</td>
                      <td>{c.reason}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <form className="panel admin-panel admin-form" onSubmit={(e) => void submit(e)}>
          <div className="panel-heading"><div><span className="eyebrow">ADJUST STOCK</span><h2>Record correction</h2></div></div>
          <label>Batch
            <ProductBatchAutocomplete
              batches={batches}
              value={batchId}
              onSelect={(b) => setBatchId(b ? String(b.id) : '')}
              placeholder="Search batch by product, SKU, or batch…"
            />
          </label>
          <div className="admin-form-grid">
            <label>Direction<select value={direction} onChange={(e) => setDirection(e.target.value === 'increase' ? 'increase' : 'decrease')}><option value="decrease">Decrease (-)</option><option value="increase">Increase (+)</option></select></label>
            <label>Quantity<input type="number" min="1" required value={qty} onChange={(e) => setQty(e.target.value)} /></label>
          </div>
          <label>Reason<textarea required rows={2} value={reason} onChange={(e) => setReason(e.target.value)} /></label>
          <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Apply correction'}</button>
        </form>
      </div>
    </AdminModuleShell>
  )
}

export function CombosScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [combos, setCombos] = useState<ProductCombo[]>([])
  const [products, setProducts] = useState<{ id: number; name: string; sku: string; storefrontPrice: number | null }[]>([])
  const [editingId, setEditingId] = useState<number | null>(null)
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [comboPrice, setComboPrice] = useState('')
  const [displayOrder, setDisplayOrder] = useState('0')
  const [isActive, setIsActive] = useState(true)
  const [imageUrl, setImageUrl] = useState('')
  const [imageFile, setImageFile] = useState<File | null>(null)
  const [items, setItems] = useState<ComboItem[]>([])
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ combos: ProductCombo[]; products: { id: number; name: string; sku: string; storefrontPrice: number | null }[] }>('/api/admin/combos', { signal: controller.signal })
      .then((res) => { setCombos(res.combos); setProducts(res.products) })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load combos.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  function resetForm() {
    setEditingId(null); setName(''); setDescription(''); setComboPrice(''); setDisplayOrder(String(combos.length))
    setIsActive(true); setImageUrl(''); setImageFile(null); setItems([])
  }

  function startEdit(c: ProductCombo) {
    setEditingId(c.id); setName(c.name); setDescription(c.description ?? '')
    setComboPrice(String(c.comboPrice)); setDisplayOrder(String(c.displayOrder))
    setIsActive(c.isActive); setImageUrl(c.imageUrl ?? ''); setImageFile(null)
    setItems(c.items.map((it) => ({ productItemId: it.productItemId, quantity: it.quantity })))
  }

  async function save(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    const body = new FormData()
    body.set('Name', name); body.set('Description', description); body.set('ComboPrice', comboPrice)
    body.set('DisplayOrder', displayOrder); body.set('IsActive', String(isActive))
    body.set('ImageUrl', imageUrl); body.set('ItemsJson', JSON.stringify(items))
    if (imageFile) body.set('ImageFile', imageFile)
    try {
      await apiRequest(
        editingId === null ? '/api/admin/combos' : `/api/admin/combos/${editingId}`,
        { method: editingId === null ? 'POST' : 'PUT', body },
        csrfToken,
      )
      setNotice(editingId === null ? 'Combo created.' : 'Combo updated.')
      resetForm(); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save combo.')
    } finally { setSaving(false) }
  }

  async function deleteCombo(c: ProductCombo) {
    if (!csrfToken || !window.confirm(`Delete combo “${c.name}”?`)) return
    try {
      await apiRequest<void>(`/api/admin/combos/${c.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Combo deleted.'); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete combo.')
    }
  }

  return (
    <AdminModuleShell activeModule="Combos" title="Product combos" eyebrow="BUNDLES & SETS" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar">
            <h2>{combos.length} combos</h2>
            <button className="secondary-button" type="button" onClick={resetForm}>New combo</button>
          </div>
          {loading ? <p className="empty-state">Loading combos…</p> : combos.length === 0 ? <p className="empty-state">No combos created.</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Combo</th><th>Price</th><th>Items</th><th>Status</th><th /></tr></thead>
                <tbody>
                  {combos.map((c) => (
                    <tr key={c.id}>
                      <td><strong>{c.name}</strong><small>Saves {currency.format(c.savings)}</small></td>
                      <td>{currency.format(c.comboPrice)}</td>
                      <td>{c.items.length}</td>
                      <td><span className={`badge ${c.isActive ? 'success' : ''}`}>{c.isActive ? 'Active' : 'Inactive'}</span></td>
                      <td className="row-actions">
                        <button className="text-button" type="button" onClick={() => startEdit(c)}>Edit</button>
                        <button className="text-button danger-text" type="button" onClick={() => void deleteCombo(c)}>Delete</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <form className="panel admin-panel admin-form" onSubmit={(e) => void save(e)}>
          <div className="panel-heading"><div><span className="eyebrow">{editingId === null ? 'NEW COMBO' : `EDITING #${editingId}`}</span><h2>{editingId === null ? 'Create combo' : 'Edit combo'}</h2></div></div>
          <label>Name<input required value={name} onChange={(e) => setName(e.target.value)} /></label>
          <label>Description<textarea rows={2} value={description} onChange={(e) => setDescription(e.target.value)} /></label>
          <div className="admin-form-grid">
            <label>Combo price (₹)<input type="number" step="0.01" required value={comboPrice} onChange={(e) => setComboPrice(e.target.value)} /></label>
            <label>Display order<input type="number" value={displayOrder} onChange={(e) => setDisplayOrder(e.target.value)} /></label>
          </div>
          <label className="admin-check-label"><input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} /> Active</label>
          {imageUrl && <img className="category-image-preview" src={imageUrl} alt="Combo" />}
          <label>Combo image<input type="file" accept="image/*" onChange={(e) => setImageFile(e.target.files?.[0] ?? null)} /></label>
          <div className="attribute-editor-heading">
            <strong>Included products</strong>
            <button className="text-button" type="button" onClick={() => setItems((c) => [...c, { productItemId: products[0]?.id ?? 0, quantity: 1 }])}>+ Add item</button>
          </div>
          {items.map((item, idx) => (
            <div key={idx} className="line-item-row" style={{ gridTemplateColumns: '2fr 80px auto' }}>
              <ProductAutocomplete
                products={products}
                value={item.productItemId ? String(item.productItemId) : ''}
                onSelect={(p) => setItems((c) => c.map((x, i) => i === idx ? { ...x, productItemId: p ? p.id : 0 } : x))}
              />
              <input type="number" min="1" value={item.quantity} onChange={(e) => setItems((c) => c.map((x, i) => i === idx ? { ...x, quantity: Number(e.target.value) } : x))} />
              <button className="text-button danger-text" type="button" onClick={() => setItems((c) => c.filter((_, i) => i !== idx))}>✕</button>
            </div>
          ))}
          <div className="category-editor-actions">
            <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save combo'}</button>
            {editingId !== null && <button className="secondary-button" type="button" onClick={resetForm}>Cancel</button>}
          </div>
        </form>
      </div>
    </AdminModuleShell>
  )
}
