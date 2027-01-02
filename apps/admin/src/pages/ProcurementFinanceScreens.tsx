import { useEffect, useState, type FormEvent } from 'react'
import { apiRequest, currency, formatDate, generateSkuFromName } from '../api'
import { AdminModuleShell } from '../components/AdminModuleShell'
import { ProductAutocomplete, SupplierAutocomplete } from '../components/ProductBatchAutocomplete'
import { isStaffOnly, type ScreenProps } from '../types'

type PurchaseOrderLine = {
  id: number
  productItemId: number
  productItemName: string
  productItemSku: string
  quantity: number
  unitCost?: number
  costPrice?: number
  gstRate?: number
  taxAmount?: number
  sellingPrice?: number | null
  deliveryCharge?: number | null
  otherCharge?: number | null
}

type PurchaseOrder = {
  id: number
  orderNumber: string
  purchaseInvoiceNumber?: string | null
  supplierName: string
  orderDate: string
  status: string
  paymentStatus?: string
  supplierPaymentStatus?: string
  paymentMethod?: string
  balanceAmount?: number | null
  totalAmount: number
  totalTaxAmount?: number
  grandTotal?: number
  items: PurchaseOrderLine[]
}

type PagedPOs = {
  items: PurchaseOrder[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

type Expense = {
  id: number
  expenseCategoryId: number
  categoryName: string
  description: string
  amount: number
  expenseDate: string
  paymentMethod: string
  paidByPartnerId: number | null
  paidByPartnerName: string | null
  notes: string | null
}

type ExpenseCategory = { id: number; name: string; description: string | null }

type BankTransaction = {
  id: number
  transactionDate: string
  type: 'In' | 'Out' | string
  amount: number
  description: string
  reference: string | null
}

type BankSummary = {
  totalIn: number
  totalOut: number
  availableBalance: number
  transactions: BankTransaction[]
}

type ParsedCsvPoRow = {
  name: string
  sku: string
  barcode: string
  categoryName: string
  productTypeName: string
  quantity: string
  costPrice: string
  sellingPrice: string
  gstRate: string
  hsnCode: string
  reorderLevel: string
  matchedProductId?: number
}

function parseCsvText(text: string): string[][] {
  const rows: string[][] = []
  let row: string[] = []
  let cell = ''
  let inQuotes = false
  const clean = text.replace(/^\uFEFF/, '')
  for (let i = 0; i < clean.length; i++) {
    const ch = clean[i]
    if (inQuotes) {
      if (ch === '"' && clean[i + 1] === '"') {
        cell += '"'
        i++
      } else if (ch === '"') {
        inQuotes = false
      } else {
        cell += ch
      }
    } else if (ch === '"') {
      inQuotes = true
    } else if (ch === ',') {
      row.push(cell.trim())
      cell = ''
    } else if (ch === '\r' || ch === '\n') {
      if (ch === '\r' && clean[i + 1] === '\n') i++
      row.push(cell.trim())
      if (row.some((c) => c.length > 0)) rows.push(row)
      row = []
      cell = ''
    } else {
      cell += ch
    }
  }
  row.push(cell.trim())
  if (row.some((c) => c.length > 0)) rows.push(row)
  return rows
}

type PoProductGroup = {
  id: number
  name: string
  gstRate: number
  tracksSerial: boolean
  variants: {
    id: number
    sku: string
    variantName: string
    sellingPrice: number
    storefrontPrice: number | null
    attributeValues: { attributeId: number; attributeName: string; value: string }[]
  }[]
}

export function PurchaseOrdersScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const gstEnabled = Boolean(session.gstEnabled || session.modules.includes('Gst'))
  const [data, setData] = useState<PagedPOs | null>(null)
  const [products, setProducts] = useState<{ id: number; name: string; sku: string; barcode?: string | null; gstRate?: number; tracksSerial?: boolean }[]>([])
  const [productGroups, setProductGroups] = useState<PoProductGroup[]>([])
  const [suppliers, setSuppliers] = useState<string[]>([])
  const [productLookups, setProductLookups] = useState<{
    categories: { id: number; name: string; productTypeId: number; isActive: boolean }[]
    productTypes: {
      id: number
      name: string
      attributes: { id: number; name: string; dataType: string; isRequired: boolean; isVariant?: boolean; defaultValue: string | null }[]
    }[]
  } | null>(null)
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [searchInput, setSearchInput] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  const [showCreate, setShowCreate] = useState(false)
  const [editingPoId, setEditingPoId] = useState<number | null>(null)
  const [editingPoOrderNumber, setEditingPoOrderNumber] = useState('')
  const [supplierName, setSupplierName] = useState('')
  const [purchaseInvoiceNumber, setPurchaseInvoiceNumber] = useState('')
  const [orderDate, setOrderDate] = useState(() => new Date().toISOString().slice(0, 10))
  const [paymentStatus, setPaymentStatus] = useState('Unpaid')
  const [paymentMethod, setPaymentMethod] = useState('Cash')
  const [paidAmount, setPaidAmount] = useState('0')
  const [lines, setLines] = useState<{ id?: number; productItemId: string; quantity: string; costPrice: string; sellingPrice: string; gstRate: string; serialNumbers?: string }[]>([])
  const [saving, setSaving] = useState(false)

  // Quick add new product inside PO modal
  const [showNewProduct, setShowNewProduct] = useState(false)
  const [newProdSku, setNewProdSku] = useState('')
  const [newProdSkuManual, setNewProdSkuManual] = useState(false)
  const [newProdBarcode, setNewProdBarcode] = useState('')
  const [newProdName, setNewProdName] = useState('')
  const [newProdTypeId, setNewProdTypeId] = useState('')
  const [newProdCategoryId, setNewProdCategoryId] = useState('')
  const [newProdReorder, setNewProdReorder] = useState('5')
  const [newProdGstRate, setNewProdGstRate] = useState('0')
  const [newProdHsnCode, setNewProdHsnCode] = useState('')
  const [newProdAttrValues, setNewProdAttrValues] = useState<Record<number, string>>({})
  const [newProdVariantInputs, setNewProdVariantInputs] = useState<Record<number, string>>({})
  const [savingProduct, setSavingProduct] = useState(false)

  // Bulk add variant pack inside PO modal
  const [showPackModal, setShowPackModal] = useState(false)
  const [packGroupId, setPackGroupId] = useState('')
  const [packSearch, setPackSearch] = useState('')
  const [packCost, setPackCost] = useState('')
  const [packSell, setPackSell] = useState('')
  const [packGst, setPackGst] = useState('0')
  const [packQtys, setPackQtys] = useState<Record<number, string>>({})
  const [receivingPo, setReceivingPo] = useState<PurchaseOrder | null>(null)
  const [receiveSerials, setReceiveSerials] = useState<Record<number, string>>({})
  const [receivingSaving, setReceivingSaving] = useState(false)

  // Import CSV inside PO modal
  const [showCsvModal, setShowCsvModal] = useState(false)
  const [csvFileName, setCsvFileName] = useState('')
  const [csvRows, setCsvRows] = useState<ParsedCsvPoRow[]>([])
  const [csvDefaultTypeId, setCsvDefaultTypeId] = useState('')
  const [csvDefaultCategoryId, setCsvDefaultCategoryId] = useState('')
  const [csvError, setCsvError] = useState<string | null>(null)
  const [csvImporting, setCsvImporting] = useState(false)

  const [returningPo, setReturningPo] = useState<PurchaseOrder | null>(null)
  const [viewingPo, setViewingPo] = useState<PurchaseOrder | null>(null)
  const [poReturnQtys, setPoReturnQtys] = useState<Record<number, number>>({})
  const [poReturnReason, setPoReturnReason] = useState('')
  const [returningPoSaving, setReturningPoSaving] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    const query = new URLSearchParams({ page: String(page), pageSize: '25' })
    if (search) query.set('search', search)
    apiRequest<PagedPOs>(`/api/admin/purchase-orders?${query}`, { signal: controller.signal })
      .then(setData)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load purchase orders.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [page, search, refreshKey])

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{
      products: { id: number; name: string; sku: string; barcode?: string | null; gstRate?: number; tracksSerial?: boolean }[]
      productGroups?: PoProductGroup[]
      suppliers?: string[]
    }>('/api/admin/purchase-orders/lookups', { signal: controller.signal })
      .then((res) => {
        setProducts(res.products)
        setProductGroups(res.productGroups ?? [])
        setSuppliers(res.suppliers ?? [])
      })
      .catch(() => {})
    return () => controller.abort()
  }, [refreshKey])

  function openNew() {
    setEditingPoId(null)
    setEditingPoOrderNumber('')
    setSupplierName('')
    setPurchaseInvoiceNumber('')
    setOrderDate(new Date().toISOString().slice(0, 10))
    setPaymentStatus('Unpaid')
    setPaymentMethod('Cash')
    setPaidAmount('0')
    setLines([{ productItemId: '', quantity: '', costPrice: '', sellingPrice: '', gstRate: '0' }])
    setShowCreate(true); setError(null); setNotice(null)
  }

  function openEditPo(po: PurchaseOrder) {
    setEditingPoId(po.id)
    setEditingPoOrderNumber(po.orderNumber)
    setSupplierName(po.supplierName)
    setPurchaseInvoiceNumber(po.purchaseInvoiceNumber ?? '')
    setOrderDate(po.orderDate ? po.orderDate.slice(0, 10) : new Date().toISOString().slice(0, 10))
    const pStatus = po.paymentStatus ?? po.supplierPaymentStatus ?? 'Unpaid'
    setPaymentStatus(pStatus)
    setPaymentMethod(po.paymentMethod ?? 'Cash')
    const paid = pStatus === 'Paid' ? po.totalAmount : Math.max(0, po.totalAmount - (po.balanceAmount ?? po.totalAmount))
    setPaidAmount(String(paid))
    setLines(po.items.map((it) => ({
      id: it.id,
      productItemId: String(it.productItemId),
      quantity: String(it.quantity),
      costPrice: String(it.unitCost ?? it.costPrice ?? ''),
      sellingPrice: it.sellingPrice != null ? String(it.sellingPrice) : '',
      gstRate: String(it.gstRate ?? 0),
    })))
    setShowCreate(true); setError(null); setNotice(null)
  }

  function openPackModal() {
    setPackGroupId(productGroups[0] ? String(productGroups[0].id) : '')
    setPackSearch('')
    setPackCost('')
    setPackSell('')
    setPackGst(productGroups[0] ? String(productGroups[0].gstRate ?? 0) : '0')
    setPackQtys({})
    setShowPackModal(true)
  }

  function addPackToPo(e: FormEvent) {
    e.preventDefault()
    const entries = products
      .filter((p) => Number(packQtys[p.id]) > 0)
      .map((p) => ({
        productItemId: String(p.id),
        quantity: String(packQtys[p.id]),
        costPrice: packCost,
        sellingPrice: packSell,
        gstRate: gstEnabled ? (Number(packGst) > 0 ? packGst : String(p.gstRate ?? 0)) : '0',
      }))
    if (entries.length === 0) {
      setError('Enter quantity for at least one variant.')
      return
    }
    setLines((curr) => {
      const cleaned = curr.filter((l) => l.productItemId)
      return [...cleaned, ...entries]
    })
    setShowPackModal(false)
  }

  async function ensureProductLookups() {
    if (productLookups) return productLookups
    const res = await apiRequest<{
      categories: { id: number; name: string; productTypeId: number; isActive: boolean }[]
      productTypes: {
        id: number
        name: string
        attributes: { id: number; name: string; dataType: string; isRequired: boolean; isVariant?: boolean; defaultValue: string | null }[]
      }[]
    }>('/api/admin/products/lookups')
    setProductLookups(res)
    return res
  }

  async function openCsvModal() {
    setCsvFileName('')
    setCsvRows([])
    setCsvError(null)
    setShowCsvModal(true)
    try {
      const lookups = await ensureProductLookups()
      const firstType = lookups.productTypes[0]
      if (firstType && !csvDefaultTypeId) {
        setCsvDefaultTypeId(String(firstType.id))
        const firstCat = lookups.categories.find((c) => c.isActive && c.productTypeId === firstType.id)
        if (firstCat) setCsvDefaultCategoryId(String(firstCat.id))
      } else if (!csvDefaultCategoryId) {
        const anyCat = lookups.categories.find((c) => c.isActive)
        if (anyCat) {
          setCsvDefaultTypeId(String(anyCat.productTypeId))
          setCsvDefaultCategoryId(String(anyCat.id))
        }
      }
    } catch {
      setCsvError('Unable to load categories and product types.')
    }
  }

  function downloadCsvSample() {
    const header = gstEnabled
      ? 'Product Name,SKU,Barcode,Category,Product Type,Qty,Unit Cost,Selling Price,GST %,HSN Code,Reorder Level'
      : 'Product Name,SKU,Barcode,Category,Product Type,Qty,Unit Cost,Selling Price,Reorder Level'
    const row1 = gstEnabled
      ? 'Cotton Shirt - M,COT-SHI-1001,,Mens Shirt,Readymade,10,450,799,5,6205,5'
      : 'Cotton Shirt - M,COT-SHI-1001,,Mens Shirt,Readymade,10,450,799,5'
    const row2 = gstEnabled
      ? 'Linen Kurta - L,,,Ethnic Wear,Readymade,5,600,1099,5,6205,5'
      : 'Linen Kurta - L,,,Ethnic Wear,Readymade,5,600,1099,5'
    const blob = new Blob([[header, row1, row2].join('\n')], { type: 'text/csv;charset=utf-8;' })
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = 'purchase-order-import-template.csv'
    link.click()
    URL.revokeObjectURL(url)
  }

  async function handleCsvFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    if (!file) return
    setCsvFileName(file.name)
    setCsvError(null)
    try {
      const text = await file.text()
      const matrix = parseCsvText(text)
      if (matrix.length < 2) {
        setCsvRows([])
        setCsvError('CSV must have a header row and at least one data row.')
        return
      }
      const norm = (s: string) => s.toLowerCase().replace(/[^a-z0-9]/g, '')
      const headers = matrix[0].map(norm)
      const findCol = (...keys: string[]) => headers.findIndex((h) => keys.includes(h))

      const nameIdx = findCol('productname', 'product', 'name', 'itemname', 'item', 'title')
      const skuIdx = findCol('sku', 'itemcode', 'code')
      const barcodeIdx = findCol('barcode', 'qr', 'qrcode', 'ean', 'upc')
      const catIdx = findCol('category', 'categoryname')
      const typeIdx = findCol('producttype', 'type')
      const qtyIdx = findCol('qty', 'quantity', 'count')
      const costIdx = findCol('unitcost', 'cost', 'costprice', 'purchaseprice', 'rate', 'price')
      const sellIdx = findCol('sellingprice', 'sell', 'sellprice', 'saleprice', 'mrp')
      const gstIdx = findCol('gst', 'gstrate', 'gstpercent', 'tax', 'taxrate')
      const hsnIdx = findCol('hsn', 'hsncode')
      const reorderIdx = findCol('reorder', 'reorderlevel', 'minstock')

      if (nameIdx < 0 && skuIdx < 0 && barcodeIdx < 0) {
        setCsvRows([])
        setCsvError('CSV header must include at least "Product Name", "SKU", or "Barcode".')
        return
      }

      const parsed: ParsedCsvPoRow[] = []
      for (let r = 1; r < matrix.length; r++) {
        const cols = matrix[r]
        const name = nameIdx >= 0 ? (cols[nameIdx] ?? '') : ''
        const sku = skuIdx >= 0 ? (cols[skuIdx] ?? '') : ''
        const barcode = barcodeIdx >= 0 ? (cols[barcodeIdx] ?? '') : ''
        if (!name && !sku && !barcode) continue

        const match = products.find((p) =>
          (sku && p.sku.toLowerCase() === sku.toLowerCase()) ||
          (barcode && p.barcode && p.barcode.toLowerCase() === barcode.toLowerCase()) ||
          (name && p.name.toLowerCase() === name.toLowerCase()),
        )

        const qtyRaw = qtyIdx >= 0 ? (cols[qtyIdx] ?? '') : '1'
        const qtyNum = Number(qtyRaw)
        parsed.push({
          name: name || match?.name || '',
          sku,
          barcode,
          categoryName: catIdx >= 0 ? (cols[catIdx] ?? '') : '',
          productTypeName: typeIdx >= 0 ? (cols[typeIdx] ?? '') : '',
          quantity: Number.isFinite(qtyNum) && qtyNum > 0 ? String(qtyNum) : '1',
          costPrice: costIdx >= 0 ? (cols[costIdx] ?? '0') : '0',
          sellingPrice: sellIdx >= 0 ? (cols[sellIdx] ?? '0') : '0',
          gstRate: gstIdx >= 0 ? (cols[gstIdx] ?? String(match?.gstRate ?? 0)) : String(match?.gstRate ?? 0),
          hsnCode: hsnIdx >= 0 ? (cols[hsnIdx] ?? '') : '',
          reorderLevel: reorderIdx >= 0 ? (cols[reorderIdx] ?? '5') : '5',
          matchedProductId: match?.id,
        })
      }

      if (parsed.length === 0) {
        setCsvRows([])
        setCsvError('No valid product rows found in the CSV file.')
        return
      }
      setCsvRows(parsed)
    } catch {
      setCsvError('Could not read the CSV file.')
    }
  }

  async function importCsvToPo(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || csvRows.length === 0) return
    const hasUnmatched = csvRows.some((r) => !r.matchedProductId)
    if (hasUnmatched && (!csvDefaultCategoryId || !csvDefaultTypeId)) {
      const anyUnmatchedWithoutCat = csvRows.some((r) => !r.matchedProductId && !r.categoryName.trim())
      if (anyUnmatchedWithoutCat) {
        setCsvError('Select a default Product type and Category for new products.')
        return
      }
    }

    setCsvImporting(true)
    setCsvError(null)
    try {
      const res = await apiRequest<{
        items: { index: number; productId: number; name: string; sku: string; gstRate: number; isNew: boolean }[]
      }>('/api/admin/purchase-orders/resolve-csv-products', {
        method: 'POST',
        body: JSON.stringify({
          defaultProductTypeId: Number(csvDefaultTypeId) || 0,
          defaultCategoryId: Number(csvDefaultCategoryId) || 0,
          rows: csvRows.map((r) => ({
            sku: r.sku || null,
            barcode: r.barcode || null,
            name: r.name,
            categoryName: r.categoryName || null,
            productTypeName: r.productTypeName || null,
            gstRate: gstEnabled ? (Number(r.gstRate) || 0) : 0,
            hsnCode: r.hsnCode || null,
            reorderLevel: Number(r.reorderLevel) || 5,
          })),
        }),
      }, csrfToken)

      const resolved = res.items ?? []
      const newProds = resolved.filter((x) => x.isNew)
      if (newProds.length > 0) {
        setProducts((prev) => {
          const seen = new Set(prev.map((p) => p.id))
          const additions = newProds
            .filter((x) => !seen.has(x.productId))
            .map((x) => ({ id: x.productId, name: x.name, sku: x.sku, gstRate: x.gstRate }))
          return [...prev, ...additions]
        })
      }

      const importedLines = resolved.map((item) => {
        const src = csvRows[item.index]
        return {
          productItemId: String(item.productId),
          quantity: src?.quantity || '1',
          costPrice: src?.costPrice || '0',
          sellingPrice: src?.sellingPrice || '0',
          gstRate: gstEnabled ? String(Number(src?.gstRate) || item.gstRate || 0) : '0',
        }
      })

      setLines((curr) => {
        const cleaned = curr.filter((l) => l.productItemId)
        return [...cleaned, ...importedLines]
      })
      setShowCsvModal(false)
      setNotice(
        newProds.length > 0
          ? `Imported ${importedLines.length} item(s) from CSV (${newProds.length} new product${newProds.length === 1 ? '' : 's'} added to database).`
          : `Imported ${importedLines.length} item(s) from CSV.`,
      )
    } catch (err) {
      setCsvError(err instanceof Error ? err.message : 'Failed to import CSV.')
    } finally {
      setCsvImporting(false)
    }
  }

  async function openNewProductModal() {
    setNewProdSku(''); setNewProdSkuManual(false); setNewProdBarcode(''); setNewProdName(''); setNewProdTypeId(''); setNewProdCategoryId(''); setNewProdReorder('5')
    setNewProdGstRate('0'); setNewProdHsnCode(''); setNewProdAttrValues({}); setNewProdVariantInputs({})
    setShowNewProduct(true)
    if (!productLookups) {
      try {
        const res = await apiRequest<{
          categories: { id: number; name: string; productTypeId: number; isActive: boolean }[]
          productTypes: {
            id: number
            name: string
            attributes: { id: number; name: string; dataType: string; isRequired: boolean; isVariant?: boolean; defaultValue: string | null }[]
          }[]
        }>('/api/admin/products/lookups')
        setProductLookups(res)
      } catch {
        setError('Unable to load categories and product types for new product.')
      }
    }
  }

  async function createQuickProduct(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSavingProduct(true); setError(null)
    const activeType = productLookups?.productTypes.find((t) => t.id === Number(newProdTypeId))
    const variantAxes = (activeType?.attributes ?? [])
      .filter((a) => a.isVariant)
      .map((a) => ({
        attr: a,
        values: (newProdVariantInputs[a.id] ?? '').split(',').map((v) => v.trim()).filter(Boolean),
      }))
      .filter((x) => x.values.length > 0)

    try {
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
        const createdItems: { id: number; name: string; sku: string; gstRate?: number }[] = []
        for (const combo of combos.slice(0, 50)) {
          const variantName = `${newProdName.trim()} - ${combo.label}`
          const body = new FormData()
          body.set('Sku', generateSkuFromName(variantName))
          body.set('Name', variantName)
          body.set('CategoryId', newProdCategoryId)
          body.set('ProductTypeId', newProdTypeId)
          body.set('ReorderLevel', newProdReorder || '5')
          body.set('GstRate', gstEnabled ? (newProdGstRate || '0') : '0')
          if (gstEnabled && newProdHsnCode.trim()) body.set('HsnCode', newProdHsnCode.trim())
          body.set('IsActive', 'true')
          body.set('IsPublishedOnline', 'true')
          body.set('ExistingImagesJson', '[]')
          const mergedAttrs = (activeType?.attributes ?? []).map((a) => ({
            productAttributeId: a.id,
            value: combo.attrs[a.id] ?? (a.dataType === 'Dropdown' ? (newProdAttrValues[a.id] ?? '') : (newProdAttrValues[a.id] ?? a.defaultValue ?? '')),
          })).filter((a) => a.value !== '')
          body.set('AttributesJson', JSON.stringify(mergedAttrs))
          const created = await apiRequest<{ id: number; name: string; sku: string; gstRate?: number }>('/api/admin/products', { method: 'POST', body }, csrfToken)
          createdItems.push(created)
        }
        setProducts((curr) => [...curr, ...createdItems])
        setLines((curr) => [
          ...curr.filter((l) => l.productItemId),
          ...createdItems.map((c) => ({ productItemId: String(c.id), quantity: '', costPrice: '', sellingPrice: '', gstRate: String(c.gstRate ?? (Number(newProdGstRate) || 0)) })),
        ])
        setShowNewProduct(false)
        setNotice(`Created ${createdItems.length} product variants and added to PO.`)
        return
      }

      const body = new FormData()
      body.set('Sku', newProdSku.trim())
      if (newProdBarcode.trim()) body.set('Barcode', newProdBarcode.trim())
      body.set('Name', newProdName.trim())
      body.set('CategoryId', newProdCategoryId)
      body.set('ProductTypeId', newProdTypeId)
      body.set('ReorderLevel', newProdReorder || '5')
      body.set('GstRate', gstEnabled ? (newProdGstRate || '0') : '0')
      if (gstEnabled && newProdHsnCode.trim()) body.set('HsnCode', newProdHsnCode.trim())
      body.set('IsActive', 'true')
      body.set('IsPublishedOnline', 'true')
      body.set('ExistingImagesJson', '[]')
      const attrsPayload = (activeType?.attributes ?? []).map((a) => ({
        productAttributeId: a.id,
        value: a.dataType === 'Dropdown' ? (newProdAttrValues[a.id] ?? '') : (newProdAttrValues[a.id] ?? a.defaultValue ?? ''),
      })).filter((a) => a.value !== '')
      body.set('AttributesJson', JSON.stringify(attrsPayload))
      const created = await apiRequest<{ id: number; name: string; sku: string; gstRate?: number }>('/api/admin/products', { method: 'POST', body }, csrfToken)
      setProducts((curr) => [...curr, { id: created.id, name: created.name, sku: created.sku, gstRate: created.gstRate }])
      setLines((curr) => {
        const blankIdx = curr.findIndex((l) => !l.productItemId)
        if (blankIdx >= 0) {
          return curr.map((l, i) => i === blankIdx ? { ...l, productItemId: String(created.id), gstRate: String(created.gstRate ?? (Number(newProdGstRate) || 0)) } : l)
        }
        return [...curr, { productItemId: String(created.id), quantity: '', costPrice: '', sellingPrice: '', gstRate: String(created.gstRate ?? (Number(newProdGstRate) || 0)) }]
      })
      setShowNewProduct(false)
      setNotice(`Product "${created.name}" created and selected.`)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create product.')
    } finally { setSavingProduct(false) }
  }

  async function savePo(andReceive: boolean) {
    if (!csrfToken) return
    if (!supplierName.trim()) {
      setError('Supplier name is required.')
      return
    }
    const parsedItems = lines
      .filter((l) => l.productItemId && Number(l.quantity) > 0)
      .map((l) => ({
        id: l.id ?? 0,
        productItemId: Number(l.productItemId),
        quantity: Number(l.quantity),
        unitCost: Number(l.costPrice) || 0,
        costPrice: Number(l.costPrice) || 0,
        gstRate: gstEnabled ? (Number(l.gstRate) || 0) : 0,
        sellingPrice: Number(l.sellingPrice) || 0,
        deliveryCharge: 0,
        otherCharge: 0,
      }))
    if (parsedItems.length === 0 || parsedItems.length !== lines.length) {
      setError('Select a product and enter a valid quantity for every line item.')
      return
    }
    const totalPo = parsedItems.reduce((sum, l) => sum + l.quantity * l.unitCost, 0)
    const balanceAmount = paymentStatus === 'Paid'
      ? 0
      : paymentStatus === 'Partial'
        ? Math.max(0, totalPo - (Number(paidAmount) || 0))
        : totalPo
    setSaving(true); setError(null); setNotice(null)
    try {
      const saved = await apiRequest<PurchaseOrder>(
        editingPoId === null ? '/api/admin/purchase-orders' : `/api/admin/purchase-orders/${editingPoId}`,
        {
          method: editingPoId === null ? 'POST' : 'PUT',
          body: JSON.stringify({
            id: editingPoId ?? 0,
            orderNumber: editingPoId === null ? undefined : editingPoOrderNumber,
            supplierName: supplierName.trim(),
            purchaseInvoiceNumber: purchaseInvoiceNumber.trim() || null,
            orderDate: new Date(orderDate).toISOString(),
            paymentStatus,
            paymentMethod,
            balanceAmount,
            items: parsedItems,
          }),
        },
        csrfToken,
      )
      if (andReceive && saved?.id) {
        await apiRequest(`/api/admin/purchase-orders/${saved.id}/receive`, {
          method: 'POST',
          body: JSON.stringify({
            lineItems: (saved.items ?? []).map((it) => {
              const srcLine = lines.find((l) => Number(l.productItemId) === it.productItemId)
              const serials = (srcLine?.serialNumbers ?? '')
                .split(/[\n,]+/)
                .map((s) => s.trim())
                .filter(Boolean)
              return {
                purchaseOrderItemId: it.id,
                sellingPrice: it.sellingPrice ?? 0,
                deliveryCharge: it.deliveryCharge ?? 0,
                otherCharge: it.otherCharge ?? 0,
                serialNumbers: serials.length > 0 ? serials : null,
              }
            }),
          }),
        }, csrfToken)
        setNotice(`${saved.orderNumber} saved and received into stock.`)
      } else {
        setNotice(editingPoId === null ? 'Purchase order saved as draft.' : `${saved.orderNumber} draft updated.`)
      }
      setShowCreate(false); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save purchase order.')
    } finally { setSaving(false) }
  }

  function createPo(e: FormEvent) {
    e.preventDefault()
    void savePo(false)
  }

  function openPoReturn(po: PurchaseOrder) {
    setReturningPo(po)
    const initial: Record<number, number> = {}
    for (const it of po.items) initial[it.id] = 0
    setPoReturnQtys(initial)
    setPoReturnReason('')
    setError(null)
  }

  async function submitPoReturn(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !returningPo) return
    const items = returningPo.items
      .map((it) => ({ purchaseOrderItemId: it.id, quantity: poReturnQtys[it.id] ?? 0 }))
      .filter((x) => x.quantity > 0)
    if (items.length === 0) {
      setError('Select at least 1 item quantity to return to supplier.')
      return
    }
    setReturningPoSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest(`/api/admin/purchase-orders/${returningPo.id}/return`, {
        method: 'POST',
        body: JSON.stringify({
          purchaseOrderId: returningPo.id,
          reason: poReturnReason || 'Supplier return',
          requestId: crypto.randomUUID(),
          items,
        }),
      }, csrfToken)
      setNotice(`Supplier return recorded for ${returningPo.orderNumber}. Stock & balances updated.`)
      setReturningPo(null)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to process supplier return.')
    } finally { setReturningPoSaving(false) }
  }

  async function receivePo(po: PurchaseOrder) {
    if (!csrfToken) return
    const needsSerials = po.items.some((it) => products.find((p) => p.id === it.productItemId)?.tracksSerial)
    if (needsSerials) {
      const initial: Record<number, string> = {}
      for (const it of po.items) initial[it.id] = ''
      setReceiveSerials(initial)
      setReceivingPo(po)
      setError(null)
      return
    }
    if (!window.confirm(`Mark ${po.orderNumber} as received and create inventory batches?`)) return
    try {
      await apiRequest(`/api/admin/purchase-orders/${po.id}/receive`, {
        method: 'POST',
        body: JSON.stringify({
          lineItems: po.items.map((it) => ({
            purchaseOrderItemId: it.id,
            sellingPrice: it.sellingPrice,
            deliveryCharge: it.deliveryCharge,
            otherCharge: it.otherCharge,
          })),
        }),
      }, csrfToken)
      setNotice(`${po.orderNumber} received into stock.`); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to receive PO.')
    }
  }

  async function submitReceiveWithSerials(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !receivingPo) return
    setReceivingSaving(true); setError(null)
    try {
      await apiRequest(`/api/admin/purchase-orders/${receivingPo.id}/receive`, {
        method: 'POST',
        body: JSON.stringify({
          lineItems: receivingPo.items.map((it) => {
            const serials = (receiveSerials[it.id] ?? '')
              .split(/[\n,]+/)
              .map((s) => s.trim())
              .filter(Boolean)
            return {
              purchaseOrderItemId: it.id,
              sellingPrice: it.sellingPrice ?? 0,
              deliveryCharge: it.deliveryCharge ?? 0,
              otherCharge: it.otherCharge ?? 0,
              serialNumbers: serials.length > 0 ? serials : null,
            }
          }),
        }),
      }, csrfToken)
      setNotice(`${receivingPo.orderNumber} received into stock with serial numbers.`)
      setReceivingPo(null)
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to receive PO.')
    } finally { setReceivingSaving(false) }
  }

  async function cancelPo(po: PurchaseOrder) {
    if (!csrfToken || !window.confirm(`Cancel ${po.orderNumber}?`)) return
    try {
      await apiRequest(`/api/admin/purchase-orders/${po.id}/cancel`, { method: 'POST', body: '{}' }, csrfToken)
      setNotice(`${po.orderNumber} cancelled.`); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to cancel PO.')
    }
  }

  async function deletePo(po: PurchaseOrder) {
    if (!csrfToken || !window.confirm(`Delete ${po.orderNumber}?`)) return
    try {
      await apiRequest<void>(`/api/admin/purchase-orders/${po.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Purchase order deleted.'); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete PO.')
    }
  }

  return (
    <AdminModuleShell
      activeModule="PurchaseOrders"
      title="Purchase orders"
      eyebrow="PROCUREMENT"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={
        <div className="row-actions">
          <button className="secondary-button" type="button" onClick={() => { openNew(); void openCsvModal() }}>Import CSV</button>
          <button className="primary-button" type="button" style={{ padding: '0 16px' }} onClick={openNew}>+ New purchase order</button>
        </div>
      }
    >
      {!(showCreate || showPackModal || showNewProduct || showCsvModal || viewingPo || returningPo || receivingPo) && error && (
        <p className="notice error-notice" role="alert">{error}</p>
      )}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <section className="panel admin-panel">
        <div className="admin-toolbar">
          <form className="admin-filters" onSubmit={(e) => { e.preventDefault(); setPage(1); setSearch(searchInput.trim()); setLoading(true) }}>
            <input placeholder="Search PO # or supplier…" value={searchInput} onChange={(e) => setSearchInput(e.target.value)} />
            <button className="secondary-button" type="submit">Search</button>
          </form>
          <span className="date-label">{data?.totalCount ?? 0} orders</span>
        </div>
        {loading ? <p className="empty-state">Loading purchase orders…</p> : !data?.items.length ? <p className="empty-state">No purchase orders found.</p> : (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>PO #</th><th>Date</th><th>Supplier</th><th>Total</th><th>Status</th><th>Payment</th><th /></tr></thead>
                <tbody>
                  {data.items.map((po) => (
                    <tr key={po.id}>
                      <td><strong>{po.orderNumber}</strong><small>{po.items.length} item(s)</small></td>
                      <td>{formatDate(po.orderDate)}</td>
                      <td>{po.supplierName}</td>
                      <td><strong>{currency.format(po.totalAmount)}</strong></td>
                      <td><span className={`badge ${po.status === 'Received' ? 'success' : po.status === 'Cancelled' ? 'danger' : 'warn'}`}>{po.status}</span></td>
                      <td><span className={`badge ${(po.paymentStatus ?? po.supplierPaymentStatus) === 'Paid' ? 'success' : 'warn'}`}>{po.paymentStatus ?? po.supplierPaymentStatus ?? 'Unpaid'}</span></td>
                      <td className="row-actions">
                        <button className="text-button" type="button" onClick={() => setViewingPo(po)}>View</button>
                        {po.status !== 'Cancelled' && (
                          <button className="text-button" type="button" onClick={() => openEditPo(po)}>Edit</button>
                        )}
                        {(po.status === 'Draft' || po.status === 'Ordered') && (
                          <>
                            <button className="text-button" type="button" onClick={() => void receivePo(po)}>Receive</button>
                            <button className="text-button danger-text" type="button" onClick={() => void cancelPo(po)}>Cancel</button>
                          </>
                        )}
                        {po.status === 'Received' && (
                          <button className="text-button" type="button" onClick={() => openPoReturn(po)}>Return</button>
                        )}
                        <button className="text-button danger-text" type="button" onClick={() => void deletePo(po)}>Delete</button>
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

      {showCreate && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <form className="modal-card admin-form" style={{ width: 'min(100%, 820px)' }} onSubmit={(e) => void createPo(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">{editingPoId === null ? 'NEW PURCHASE ORDER' : `EDIT PO · ${editingPoOrderNumber}`}</span><h2>{editingPoId === null ? 'Create purchase order' : 'Edit purchase order'}</h2></div>
              <button className="text-button" type="button" onClick={() => { setShowCreate(false); setError(null) }}>Close ✕</button>
            </div>
            {!(showPackModal || showNewProduct || showCsvModal || receivingPo) && error && <p className="notice error-notice" role="alert">{error}</p>}
            <div className="admin-form-grid">
              <label>Supplier name
                <SupplierAutocomplete
                  suppliers={suppliers}
                  value={supplierName}
                  onChange={setSupplierName}
                />
              </label>
              <label>Invoice no (optional)<input placeholder="e.g. SUP-INV-104" value={purchaseInvoiceNumber} onChange={(e) => setPurchaseInvoiceNumber(e.target.value)} /></label>
              <label>Order date<input required type="date" value={orderDate} onChange={(e) => setOrderDate(e.target.value)} /></label>
              <label>Payment status
                <select value={paymentStatus} onChange={(e) => setPaymentStatus(e.target.value)}>
                  <option value="Unpaid">Unpaid</option>
                  <option value="Partial">Partial</option>
                  <option value="Paid">Paid</option>
                </select>
              </label>
              <label>Payment method
                <select value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)}>
                  <option value="Cash">Cash</option>
                  <option value="Upi">UPI</option>
                  <option value="BankTransfer">Bank transfer</option>
                  <option value="Cheque">Cheque</option>
                  <option value="Other">Other</option>
                </select>
              </label>
              {paymentStatus === 'Partial' && (
                <label>Paid amount (₹)<input type="number" min="0" step="0.01" value={paidAmount} onChange={(e) => setPaidAmount(e.target.value)} /></label>
              )}
            </div>
            <div className="attribute-editor-heading">
              <strong>Line items ({lines.length})</strong>
              <div className="row-actions">
                <button className="secondary-button" type="button" onClick={() => void openCsvModal()}>Import CSV</button>
                <button className="secondary-button" type="button" onClick={openPackModal}>+ Add Product Variants</button>
                <button className="secondary-button" type="button" onClick={() => void openNewProductModal()}>+ New product</button>
                <button className="secondary-button" type="button" onClick={() => setLines((c) => [...c, { productItemId: '', quantity: '', costPrice: '', sellingPrice: '', gstRate: '0' }])}>+ Add item</button>
              </div>
            </div>
            {products.length === 0 && (
              <p className="notice">No products found yet. Click + New product to create one.</p>
            )}
            {lines.length > 0 && (
              <div className={`po-line-header${gstEnabled ? ' with-gst' : ''}`}>
                <span>Product</span>
                <span>Qty</span>
                <span>Unit cost (₹)</span>
                <span>Selling price (₹)</span>
                {gstEnabled && <span>GST (%)</span>}
                <span>Line total</span>
                <span />
              </div>
            )}
            {lines.map((line, idx) => {
              const matchedProd = line.productItemId ? products.find((p) => p.id === Number(line.productItemId)) : null
              const net = (Number(line.quantity) || 0) * (Number(line.costPrice) || 0)
              const tax = gstEnabled && (Number(line.gstRate) || 0) > 0 ? Math.round((net * (Number(line.gstRate) || 0)) / 100 * 100) / 100 : 0
              return (
                <div key={idx} className="admin-stack" style={{ gap: '6px' }}>
                  <div className={`po-line-row${gstEnabled ? ' with-gst' : ''}`}>
                    <ProductAutocomplete
                      products={products}
                      value={line.productItemId}
                      onSelect={(p) => {
                        const matched = p ? products.find((x) => x.id === p.id) : null
                        setLines((c) => c.map((x, i) => i === idx ? { ...x, productItemId: p ? String(p.id) : '', gstRate: String(matched?.gstRate ?? 0) } : x))
                      }}
                    />
                    <label className="po-field">
                      <span className="po-field-label">Qty</span>
                      <input required aria-label="Quantity" type="number" min="0.001" step="any" placeholder="Qty" value={line.quantity} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, quantity: e.target.value } : x))} />
                    </label>
                    <label className="po-field">
                      <span className="po-field-label">Unit cost (₹)</span>
                      <input required aria-label="Unit cost" type="number" step="0.01" min="0" placeholder="Cost" value={line.costPrice} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, costPrice: e.target.value } : x))} />
                    </label>
                    <label className="po-field">
                      <span className="po-field-label">Selling price (₹)</span>
                      <input required aria-label="Selling price" type="number" step="0.01" min="0" placeholder="Sell" value={line.sellingPrice} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, sellingPrice: e.target.value } : x))} />
                    </label>
                    {gstEnabled && (
                      <label className="po-field">
                        <span className="po-field-label">GST (%)</span>
                        <input aria-label="GST %" type="number" step="0.01" min="0" max="100" placeholder="0" value={line.gstRate} onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, gstRate: e.target.value } : x))} />
                      </label>
                    )}
                    <strong className="po-line-total">{currency.format(net + tax)}</strong>
                    <button className="text-button danger-text" type="button" aria-label="Remove item" title="Remove item" onClick={() => setLines((c) => c.filter((_, i) => i !== idx))}>✕</button>
                  </div>
                  {matchedProd?.tracksSerial && (
                    <label style={{ display: 'flex', flexDirection: 'column', gap: '4px', fontSize: '0.75rem', color: '#435165', paddingLeft: '4px' }}>
                      <span>Serial numbers ({Number(line.quantity) || 0} required when receiving, comma or newline separated)</span>
                      <input
                        placeholder="e.g. CYC-001, CYC-002"
                        value={line.serialNumbers ?? ''}
                        onChange={(e) => setLines((c) => c.map((x, i) => i === idx ? { ...x, serialNumbers: e.target.value } : x))}
                      />
                    </label>
                  )}
                  {(() => {
                    const parentGroup = matchedProd
                      ? productGroups.find((g) => g.variants.some((v) => v.id === matchedProd.id))
                      : null
                    if (!parentGroup || parentGroup.variants.length <= 1) return null
                    return (
                      <div style={{ paddingLeft: '4px' }}>
                        <button
                          type="button"
                          className="text-button"
                          onClick={() => {
                            setPackGroupId(String(parentGroup.id))
                            setPackGst(String(parentGroup.gstRate ?? 0))
                            setPackCost(line.costPrice)
                            setPackSell(line.sellingPrice)
                            setPackQtys({})
                            setShowPackModal(true)
                          }}
                        >
                          Enter quantities for all {parentGroup.variants.length} variants of “{parentGroup.name}” →
                        </button>
                      </div>
                    )
                  })()}
                </div>
              )
            })}
            {(() => {
              const subtotal = lines.reduce((sum, l) => sum + (Number(l.quantity) || 0) * (Number(l.costPrice) || 0), 0)
              const gstTotal = gstEnabled
                ? lines.reduce((sum, l) => {
                    const net = (Number(l.quantity) || 0) * (Number(l.costPrice) || 0)
                    const r = Number(l.gstRate) || 0
                    return sum + (r > 0 ? Math.round((net * r) / 100 * 100) / 100 : 0)
                  }, 0)
                : 0
              return (
                <div className="po-total-bar">
                  <span>{gstEnabled ? `Subtotal: ${currency.format(subtotal)} · GST: ${currency.format(gstTotal)}` : 'Estimated PO total'}</span>
                  <strong>{currency.format(subtotal + gstTotal)}</strong>
                </div>
              )
            })()}
            <div className="category-editor-actions">
              {editingPoId !== null && data?.items.find((x) => x.id === editingPoId)?.status === 'Received' ? (
                <button className="primary-button" type="submit" disabled={saving || lines.length === 0}>{saving ? 'Saving…' : 'Save changes'}</button>
              ) : (
                <>
                  <button className="secondary-button" type="submit" disabled={saving || lines.length === 0}>{saving ? 'Saving…' : 'Save as Draft'}</button>
                  <button className="primary-button" type="button" disabled={saving || lines.length === 0} onClick={() => void savePo(true)}>{saving ? 'Saving…' : 'Save & Receive'}</button>
                </>
              )}
              <button className="secondary-button" type="button" onClick={() => { setShowCreate(false); setError(null) }}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {showPackModal && (
        <div className="modal-backdrop" role="dialog" aria-modal="true" style={{ zIndex: 1100 }}>
          <form className="modal-card admin-form" style={{ maxWidth: '720px' }} onSubmit={addPackToPo}>
            <div className="panel-heading">
              <div><span className="eyebrow">BULK VARIANT PACK</span><h2>Add product variants to PO</h2></div>
              <button className="text-button" type="button" onClick={() => { setShowPackModal(false); setError(null) }}>Close ✕</button>
            </div>
            {error && <p className="notice error-notice" role="alert">{error}</p>}
            {productGroups.length > 0 && (
              <label>Pick product
                <select
                  value={packGroupId}
                  onChange={(e) => {
                    const gid = e.target.value
                    setPackGroupId(gid)
                    const g = productGroups.find((x) => x.id === Number(gid))
                    if (g) setPackGst(String(g.gstRate ?? 0))
                    setPackQtys({})
                  }}
                >
                  <option value="">All products (search below)</option>
                  {productGroups.map((g) => (
                    <option key={g.id} value={g.id}>{g.name} ({g.variants.length} variant{g.variants.length === 1 ? '' : 's'})</option>
                  ))}
                </select>
              </label>
            )}
            {!packGroupId && (
              <label>Filter variants by product name or SKU
                <input placeholder="e.g. Formal Shirt or Men Chappal…" value={packSearch} onChange={(e) => setPackSearch(e.target.value)} />
              </label>
            )}
            <div className="admin-form-grid">
              <label>Common Unit Cost (₹)<input required type="number" step="0.01" min="0" value={packCost} onChange={(e) => setPackCost(e.target.value)} /></label>
              <label>Common Selling Price (₹)<input required type="number" step="0.01" min="0" value={packSell} onChange={(e) => setPackSell(e.target.value)} /></label>
              {gstEnabled && (
                <label>Common GST (%)<input type="number" step="0.01" min="0" max="100" value={packGst} onChange={(e) => setPackGst(e.target.value)} /></label>
              )}
            </div>
            {(() => {
              const selectedGroup = packGroupId ? productGroups.find((g) => g.id === Number(packGroupId)) : null
              if (selectedGroup) {
                const axisNames = Array.from(
                  new Set(selectedGroup.variants.flatMap((v) => v.attributeValues.map((a) => a.attributeName).filter(Boolean))),
                )
                if (axisNames.length === 2) {
                  const [rowAttr, colAttr] = axisNames
                  const rowVals = Array.from(new Set(selectedGroup.variants.map((v) => v.attributeValues.find((a) => a.attributeName === rowAttr)?.value ?? '—')))
                  const colVals = Array.from(new Set(selectedGroup.variants.map((v) => v.attributeValues.find((a) => a.attributeName === colAttr)?.value ?? '—')))
                  return (
                    <div className="admin-table-wrap" style={{ border: '1px solid #e8ebef', borderRadius: '6px', padding: '8px' }}>
                      <table className="admin-table">
                        <thead>
                          <tr>
                            <th>{rowAttr} \ {colAttr}</th>
                            {colVals.map((cv) => <th key={cv}>{cv}</th>)}
                          </tr>
                        </thead>
                        <tbody>
                          {rowVals.map((rv) => (
                            <tr key={rv}>
                              <td><strong>{rv}</strong></td>
                              {colVals.map((cv) => {
                                const variant = selectedGroup.variants.find((v) =>
                                  (v.attributeValues.find((a) => a.attributeName === rowAttr)?.value ?? '—') === rv &&
                                  (v.attributeValues.find((a) => a.attributeName === colAttr)?.value ?? '—') === cv,
                                )
                                return (
                                  <td key={cv}>
                                    {variant ? (
                                      <input
                                        type="number"
                                        min="0"
                                        step="any"
                                        placeholder="0"
                                        style={{ width: '72px' }}
                                        value={packQtys[variant.id] ?? ''}
                                        onChange={(e) => setPackQtys((curr) => ({ ...curr, [variant.id]: e.target.value }))}
                                      />
                                    ) : '—'}
                                  </td>
                                )
                              })}
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  )
                }
                if (axisNames.length === 1) {
                  return (
                    <div style={{ display: 'flex', flexWrap: 'wrap', gap: '10px', padding: '10px', border: '1px solid #e8ebef', borderRadius: '6px', background: '#fafbfd' }}>
                      {selectedGroup.variants.map((v) => (
                        <label key={v.id} style={{ display: 'flex', flexDirection: 'column', gap: '4px', minWidth: '88px', fontSize: '0.8125rem', fontWeight: 600, color: '#354357' }}>
                          <span>{v.variantName}</span>
                          <input
                            type="number"
                            min="0"
                            step="any"
                            placeholder="0"
                            style={{ width: '88px' }}
                            value={packQtys[v.id] ?? ''}
                            onChange={(e) => setPackQtys((curr) => ({ ...curr, [v.id]: e.target.value }))}
                          />
                        </label>
                      ))}
                    </div>
                  )
                }
                return (
                  <div style={{ maxHeight: '260px', overflowY: 'auto', border: '1px solid #e8ebef', borderRadius: '6px', padding: '8px 12px' }}>
                    {selectedGroup.variants.map((v) => (
                      <div key={v.id} style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '10px', padding: '6px 0', borderBottom: '1px solid #f0f2f5' }}>
                        <div style={{ minWidth: 0 }}>
                          <strong style={{ display: 'block', fontSize: '0.875rem', color: '#242d3a' }}>{v.variantName}</strong>
                          <small style={{ color: '#6e7c8e' }}>{v.sku}</small>
                        </div>
                        <input
                          type="number"
                          min="0"
                          step="any"
                          placeholder="Qty"
                          style={{ width: '90px' }}
                          value={packQtys[v.id] ?? ''}
                          onChange={(e) => setPackQtys((curr) => ({ ...curr, [v.id]: e.target.value }))}
                        />
                      </div>
                    ))}
                  </div>
                )
              }

              return (
                <div style={{ maxHeight: '260px', overflowY: 'auto', border: '1px solid #e8ebef', borderRadius: '6px', padding: '8px 12px' }}>
                  {products
                    .filter((p) => !packSearch.trim() || p.name.toLowerCase().includes(packSearch.trim().toLowerCase()) || p.sku.toLowerCase().includes(packSearch.trim().toLowerCase()))
                    .slice(0, 40)
                    .map((p) => (
                      <div key={p.id} style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '10px', padding: '6px 0', borderBottom: '1px solid #f0f2f5' }}>
                        <div style={{ minWidth: 0 }}>
                          <strong style={{ display: 'block', fontSize: '0.875rem', color: '#242d3a' }}>{p.name}</strong>
                          <small style={{ color: '#6e7c8e' }}>{p.sku}</small>
                        </div>
                        <input
                          type="number"
                          min="0"
                          step="any"
                          placeholder="Qty"
                          style={{ width: '90px' }}
                          value={packQtys[p.id] ?? ''}
                          onChange={(e) => setPackQtys((curr) => ({ ...curr, [p.id]: e.target.value }))}
                        />
                      </div>
                    ))}
                </div>
              )
            })()}
            <div className="category-editor-actions">
              <button className="primary-button" type="submit">Add Pack to PO</button>
              <button className="secondary-button" type="button" onClick={() => setShowPackModal(false)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {receivingPo && (
        <div className="modal-backdrop" role="dialog" aria-modal="true" style={{ zIndex: 1120 }}>
          <form className="modal-card admin-form" style={{ maxWidth: '640px' }} onSubmit={(e) => void submitReceiveWithSerials(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">RECEIVE &amp; SERIALS</span><h2>Receive {receivingPo.orderNumber}</h2></div>
              <button className="text-button" type="button" onClick={() => { setReceivingPo(null); setError(null) }}>Close ✕</button>
            </div>
            {error && <p className="notice error-notice" role="alert">{error}</p>}
            {receivingPo.items.map((it) => {
              const needsSerial = products.find((p) => p.id === it.productItemId)?.tracksSerial
              return (
                <div key={it.id} className="admin-stack" style={{ gap: '6px', padding: '10px', border: '1px solid #e8ebef', borderRadius: '6px' }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', gap: '8px' }}>
                    <strong>{it.productItemName}</strong>
                    <span>Qty: <strong>{it.quantity}</strong></span>
                  </div>
                  {needsSerial && (
                    <label style={{ display: 'flex', flexDirection: 'column', gap: '4px', fontSize: '0.8125rem' }}>
                      Serial numbers ({it.quantity} required, comma or newline separated)
                      <textarea
                        required
                        rows={2}
                        placeholder="e.g. SN-1001, SN-1002"
                        value={receiveSerials[it.id] ?? ''}
                        onChange={(e) => setReceiveSerials((c) => ({ ...c, [it.id]: e.target.value }))}
                      />
                    </label>
                  )}
                </div>
              )
            })}
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={receivingSaving}>{receivingSaving ? 'Receiving…' : 'Confirm & Receive'}</button>
              <button className="secondary-button" type="button" onClick={() => { setReceivingPo(null); setError(null) }}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {showNewProduct && (
        <div className="modal-backdrop" role="dialog" aria-modal="true" style={{ zIndex: 1100 }}>
          <form className="modal-card admin-form" style={{ maxWidth: '560px' }} onSubmit={(e) => void createQuickProduct(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">QUICK ADD</span><h2>New product</h2></div>
              <button className="text-button" type="button" onClick={() => { setShowNewProduct(false); setError(null) }}>Close ✕</button>
            </div>
            {error && <p className="notice error-notice" role="alert">{error}</p>}
            <div className="admin-form-grid">
              <label>Product name<input required maxLength={200} value={newProdName} onChange={(e) => {
                const nextName = e.target.value
                setNewProdName(nextName)
                if (!newProdSkuManual) {
                  setNewProdSku(nextName.trim() ? generateSkuFromName(nextName) : '')
                }
              }} /></label>
              <label>SKU
                <div style={{ display: 'flex', gap: '6px', minWidth: 0 }}>
                  <input style={{ flex: 1, minWidth: 0 }} maxLength={50} placeholder="Auto-generated from name" value={newProdSku} onChange={(e) => { setNewProdSku(e.target.value); setNewProdSkuManual(Boolean(e.target.value.trim())) }} />
                  <button className="secondary-button" type="button" title="Generate new SKU" onClick={() => { setNewProdSku(generateSkuFromName(newProdName)); setNewProdSkuManual(false) }}>↻</button>
                </div>
              </label>
              <label>Product type
                <select required value={newProdTypeId} onChange={(e) => { setNewProdTypeId(e.target.value); setNewProdCategoryId(''); setNewProdAttrValues({}); setNewProdVariantInputs({}) }}>
                  <option value="">Select type</option>
                  {productLookups?.productTypes.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
                </select>
              </label>
              <label>Category
                <select required value={newProdCategoryId} onChange={(e) => setNewProdCategoryId(e.target.value)}>
                  <option value="">Select category</option>
                  {productLookups?.categories
                    .filter((c) => c.isActive && (!newProdTypeId || c.productTypeId === Number(newProdTypeId)))
                    .map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>
              </label>
              <label>Reorder level<input type="number" min="0" value={newProdReorder} onChange={(e) => setNewProdReorder(e.target.value)} /></label>
              {gstEnabled && (
                <>
                  <label>GST Rate (%)
                    <select value={newProdGstRate} onChange={(e) => setNewProdGstRate(e.target.value)}>
                      <option value="0">0%</option>
                      <option value="5">5%</option>
                      <option value="12">12%</option>
                      <option value="18">18%</option>
                      <option value="28">28%</option>
                    </select>
                  </label>
                  <label>HSN Code (optional)<input maxLength={20} placeholder="e.g. 6109" value={newProdHsnCode} onChange={(e) => setNewProdHsnCode(e.target.value)} /></label>
                </>
              )}
            </div>
            {(() => {
              const selectedType = productLookups?.productTypes.find((t) => t.id === Number(newProdTypeId))
              if (!selectedType || selectedType.attributes.length === 0) return null
              return (
                <>
                  <div className="admin-stack" style={{ gap: '8px' }}>
                    <strong style={{ fontSize: '0.75rem', color: '#536174' }}>Attributes ({selectedType.name})</strong>
                    <div className="admin-form-grid">
                      {selectedType.attributes.map((attr) => {
                        const hasVar = attr.isVariant && (newProdVariantInputs[attr.id] ?? '').trim().length > 0
                        if (attr.dataType === 'Dropdown') {
                          const opts = (attr.defaultValue ?? '').split(',').map((o) => o.trim()).filter(Boolean)
                          return (
                            <label key={attr.id}>
                              {attr.name}
                              <select required={attr.isRequired && !hasVar} value={newProdAttrValues[attr.id] ?? ''} onChange={(e) => setNewProdAttrValues((c) => ({ ...c, [attr.id]: e.target.value }))}>
                                <option value="">Select {attr.name}…</option>
                                {opts.map((o) => <option key={o} value={o}>{o}</option>)}
                              </select>
                            </label>
                          )
                        }
                        return (
                          <label key={attr.id}>
                            {attr.name}
                            <input
                              required={attr.isRequired && !hasVar}
                              type={attr.dataType === 'Number' ? 'number' : attr.dataType === 'Date' ? 'date' : 'text'}
                              value={newProdAttrValues[attr.id] ?? attr.defaultValue ?? ''}
                              onChange={(e) => setNewProdAttrValues((c) => ({ ...c, [attr.id]: e.target.value }))}
                            />
                          </label>
                        )
                      })}
                    </div>
                  </div>
                  {selectedType.attributes.some((a) => a.isVariant) && (
                    <div className="admin-stack" style={{ gap: '8px', padding: '10px 12px', border: '1px solid #e4e9f0', borderRadius: '6px', background: '#f8fafc' }}>
                      <strong style={{ fontSize: '0.75rem', color: '#26364b' }}>Generate variants (optional)</strong>
                      {selectedType.attributes.filter((a) => a.isVariant).map((attr) => (
                        <label key={attr.id} style={{ display: 'flex', flexDirection: 'column', gap: '6px', color: '#435165', fontSize: '0.875rem', fontWeight: 600 }}>
                          {attr.name} variants
                          <input
                            placeholder={`Comma-separated (e.g. S, M, L, XL)`}
                            value={newProdVariantInputs[attr.id] ?? ''}
                            onChange={(e) => setNewProdVariantInputs((c) => ({ ...c, [attr.id]: e.target.value }))}
                          />
                        </label>
                      ))}
                    </div>
                  )}
                </>
              )
            })()}
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={savingProduct}>{savingProduct ? 'Saving…' : 'Save product'}</button>
              <button className="secondary-button" type="button" onClick={() => { setShowNewProduct(false); setError(null) }}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {showCsvModal && (
        <div className="modal-backdrop" role="dialog" aria-modal="true" style={{ zIndex: 1120 }}>
          <form className="modal-card admin-form" style={{ width: 'min(100%, 780px)' }} onSubmit={(e) => void importCsvToPo(e)}>
            <div className="panel-heading">
              <div>
                <span className="eyebrow">BULK IMPORT</span>
                <h2>Import purchase order from CSV</h2>
              </div>
              <button className="text-button" type="button" onClick={() => setShowCsvModal(false)}>Close ✕</button>
            </div>
            {csvError && <p className="notice error-notice" role="alert">{csvError}</p>}
            <div className="admin-stack" style={{ gap: '8px' }}>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', alignItems: 'center', justifyContent: 'space-between' }}>
                <small style={{ color: '#536174' }}>
                  Existing products match by SKU, Barcode, or Name. Unmatched rows are automatically created in the catalog.
                </small>
                <button className="secondary-button" type="button" onClick={downloadCsvSample}>Download sample CSV</button>
              </div>
              <label>Select CSV file
                <input type="file" accept=".csv,text/csv" onChange={(e) => void handleCsvFileChange(e)} />
              </label>
              {csvFileName && <small style={{ color: '#536174' }}>Loaded: <strong>{csvFileName}</strong></small>}
            </div>
            <div className="admin-form-grid">
              <label>Default product type (for new products)
                <select value={csvDefaultTypeId} onChange={(e) => {
                  const nextTypeId = e.target.value
                  setCsvDefaultTypeId(nextTypeId)
                  const firstCat = productLookups?.categories.find((c) => c.isActive && c.productTypeId === Number(nextTypeId))
                  setCsvDefaultCategoryId(firstCat ? String(firstCat.id) : '')
                }}>
                  <option value="">Select type</option>
                  {productLookups?.productTypes.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
                </select>
              </label>
              <label>Default category (for new products)
                <select value={csvDefaultCategoryId} onChange={(e) => setCsvDefaultCategoryId(e.target.value)}>
                  <option value="">Select category</option>
                  {productLookups?.categories
                    .filter((c) => c.isActive && (!csvDefaultTypeId || c.productTypeId === Number(csvDefaultTypeId)))
                    .map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>
              </label>
            </div>
            {csvRows.length > 0 && (
              <>
                <div className="po-total-bar">
                  <span>
                    {csvRows.length} row(s) ready · {csvRows.filter((r) => r.matchedProductId).length} existing ·{' '}
                    <strong>{csvRows.filter((r) => !r.matchedProductId).length} new product(s) will be created</strong>
                  </span>
                </div>
                <div className="admin-table-wrap" style={{ maxHeight: '280px', overflowY: 'auto' }}>
                  <table className="admin-table">
                    <thead>
                      <tr>
                        <th>Status</th>
                        <th>Product</th>
                        <th>SKU</th>
                        <th>Category</th>
                        <th>Qty</th>
                        <th>Cost</th>
                        <th>Sell</th>
                        {gstEnabled && <th>GST %</th>}
                      </tr>
                    </thead>
                    <tbody>
                      {csvRows.map((row, idx) => (
                        <tr key={idx}>
                          <td>
                            <span className={`badge ${row.matchedProductId ? 'success' : 'warn'}`}>
                              {row.matchedProductId ? 'Existing' : 'New product'}
                            </span>
                          </td>
                          <td><strong>{row.name || '—'}</strong></td>
                          <td>{row.sku || <small style={{ color: '#6e7c8e' }}>Auto</small>}</td>
                          <td>{row.categoryName || <small style={{ color: '#6e7c8e' }}>Default</small>}</td>
                          <td>{row.quantity}</td>
                          <td>{currency.format(Number(row.costPrice) || 0)}</td>
                          <td>{currency.format(Number(row.sellingPrice) || 0)}</td>
                          {gstEnabled && <td>{Number(row.gstRate) || 0}%</td>}
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </>
            )}
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={csvImporting || csvRows.length === 0}>
                {csvImporting ? 'Importing…' : `Import ${csvRows.length || ''} item${csvRows.length === 1 ? '' : 's'} to PO`}
              </button>
              <button className="secondary-button" type="button" onClick={() => setShowCsvModal(false)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {viewingPo && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <div className="modal-card admin-stack" style={{ width: 'min(100%, 760px)' }}>
            <div className="panel-heading">
              <div>
                <span className="eyebrow">PURCHASE ORDER</span>
                <h2>{viewingPo.orderNumber} — {viewingPo.supplierName}</h2>
                <small style={{ color: '#6e7c8e' }}>
                  Date: {formatDate(viewingPo.orderDate)}
                  {viewingPo.purchaseInvoiceNumber ? ` · Invoice: ${viewingPo.purchaseInvoiceNumber}` : ''}
                  {` · Status: ${viewingPo.status} · Payment: ${viewingPo.paymentStatus ?? viewingPo.supplierPaymentStatus ?? 'Unpaid'}`}
                </small>
              </div>
              <button className="text-button" type="button" onClick={() => setViewingPo(null)}>Close ✕</button>
            </div>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Product</th><th>SKU</th><th>Qty</th><th>Unit cost</th><th>Selling price</th><th>Total</th></tr></thead>
                <tbody>
                  {viewingPo.items.map((it) => (
                    <tr key={it.id}>
                      <td>{it.productItemName}</td>
                      <td>{it.productItemSku}</td>
                      <td>{it.quantity}</td>
                      <td>{currency.format(it.unitCost ?? it.costPrice ?? 0)}</td>
                      <td>{it.sellingPrice != null ? currency.format(it.sellingPrice) : '—'}</td>
                      <td><strong>{currency.format(it.quantity * (it.unitCost ?? it.costPrice ?? 0))}</strong></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="po-total-bar">
              <span>Order total</span>
              <strong>{currency.format(viewingPo.totalAmount)}</strong>
            </div>
            <div className="category-editor-actions">
              {viewingPo.status !== 'Cancelled' && (
                <button className="primary-button" type="button" onClick={() => { const po = viewingPo; setViewingPo(null); openEditPo(po) }}>Edit PO</button>
              )}
              <button className="secondary-button" type="button" onClick={() => setViewingPo(null)}>Close</button>
            </div>
          </div>
        </div>
      )}

      {returningPo && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <form className="modal-card admin-form" onSubmit={(e) => void submitPoReturn(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">SUPPLIER RETURN</span><h2>{returningPo.orderNumber} — {returningPo.supplierName}</h2></div>
              <button className="text-button" type="button" onClick={() => { setReturningPo(null); setError(null) }}>Close ✕</button>
            </div>
            {error && <p className="notice error-notice" role="alert">{error}</p>}
            <table className="admin-table">
              <thead><tr><th>Product</th><th>Purchased Qty</th><th>Return Qty</th></tr></thead>
              <tbody>
                {returningPo.items.map((it) => (
                  <tr key={it.id}>
                    <td>{it.productItemName}</td>
                    <td>{it.quantity}</td>
                    <td>
                      <input
                        type="number"
                        min={0}
                        max={it.quantity}
                        value={poReturnQtys[it.id] ?? 0}
                        onChange={(e) => setPoReturnQtys((c) => ({ ...c, [it.id]: Math.min(it.quantity, Math.max(0, Number(e.target.value) || 0)) }))}
                      />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            <label>Reason<input required placeholder="Damaged / excess stock" value={poReturnReason} onChange={(e) => setPoReturnReason(e.target.value)} /></label>
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={returningPoSaving}>{returningPoSaving ? 'Processing…' : 'Submit return'}</button>
              <button className="secondary-button" type="button" onClick={() => setReturningPo(null)}>Cancel</button>
            </div>
          </form>
        </div>
      )}
    </AdminModuleShell>
  )
}

export function ExpensesScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [expenses, setExpenses] = useState<Expense[]>([])
  const [categories, setCategories] = useState<ExpenseCategory[]>([])
  const [catId, setCatId] = useState('')
  const [description, setDescription] = useState('')
  const [amount, setAmount] = useState('')
  const [paymentMethod, setPaymentMethod] = useState('Cash')
  const [newCatName, setNewCatName] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ expenses: Expense[]; categories: ExpenseCategory[] }>('/api/admin/expenses', { signal: controller.signal })
      .then((res) => {
        setExpenses(res.expenses); setCategories(res.categories)
        if (!catId && res.categories[0]) setCatId(String(res.categories[0].id))
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load expenses.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey, catId])

  async function createExpense(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest('/api/admin/expenses', {
        method: 'POST',
        body: JSON.stringify({
          expenseCategoryId: Number(catId),
          description,
          amount: Number(amount),
          expenseDate: new Date().toISOString(),
          paymentMethod,
          paidByPartnerId: null,
        }),
      }, csrfToken)
      setNotice('Expense recorded.'); setDescription(''); setAmount(''); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to record expense.')
    } finally { setSaving(false) }
  }

  async function createCategory(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !newCatName.trim()) return
    try {
      await apiRequest('/api/admin/expenses/categories', { method: 'POST', body: JSON.stringify({ name: newCatName.trim() }) }, csrfToken)
      setNewCatName(''); setNotice('Expense category added.'); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to add category.')
    }
  }

  async function deleteExpense(id: number) {
    if (!csrfToken || !window.confirm('Delete this expense?')) return
    try {
      await apiRequest<void>(`/api/admin/expenses/${id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Expense deleted.'); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed.')
    }
  }

  return (
    <AdminModuleShell activeModule="Expenses" title="Expenses" eyebrow="OPERATING COSTS" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar"><h2>{expenses.length} expenses</h2></div>
          {loading ? <p className="empty-state">Loading expenses…</p> : expenses.length === 0 ? <p className="empty-state">No expenses recorded.</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Date</th><th>Category</th><th>Description</th><th>Paid By</th><th>Amount</th><th /></tr></thead>
                <tbody>
                  {expenses.map((ex) => (
                    <tr key={ex.id}>
                      <td>{formatDate(ex.expenseDate)}</td>
                      <td><span className="badge">{ex.categoryName}</span></td>
                      <td>{ex.description}</td>
                      <td>{ex.paymentMethod === 'BankTransfer' ? 'Bank transfer' : ex.paymentMethod === 'Upi' ? 'UPI' : ex.paymentMethod}</td>
                      <td><strong>{currency.format(ex.amount)}</strong></td>
                      <td><button className="text-button danger-text" type="button" onClick={() => void deleteExpense(ex.id)}>Delete</button></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <div className="admin-stack">
          <form className="panel admin-panel admin-form" onSubmit={(e) => void createExpense(e)}>
            <div className="panel-heading"><div><span className="eyebrow">NEW EXPENSE</span><h2>Record expense</h2></div></div>
            <label>Category<select required value={catId} onChange={(e) => setCatId(e.target.value)}>{categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}</select></label>
            <label>Description<input required value={description} onChange={(e) => setDescription(e.target.value)} /></label>
            <div className="admin-form-grid">
              <label>Amount (₹)<input type="number" step="0.01" min="0.01" required value={amount} onChange={(e) => setAmount(e.target.value)} /></label>
              <label>Paid by<select value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)}><option value="Cash">Cash</option><option value="Upi">UPI</option><option value="BankTransfer">Bank transfer</option><option value="Cheque">Cheque</option><option value="Other">Other</option></select></label>
            </div>
            <button className="primary-button" type="submit" disabled={saving}>Record expense</button>
          </form>
          <form className="panel admin-panel admin-form" onSubmit={(e) => void createCategory(e)}>
            <div className="panel-heading"><div><span className="eyebrow">CATEGORIES</span><h2>Add expense category</h2></div></div>
            <div style={{ display: 'flex', gap: '8px', minWidth: 0 }}>
              <input placeholder="Category name" value={newCatName} onChange={(e) => setNewCatName(e.target.value)} style={{ flex: 1, minWidth: 0 }} />
              <button className="secondary-button" type="submit">Add</button>
            </div>
          </form>
        </div>
      </div>
    </AdminModuleShell>
  )
}

export function BankTransactionsScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [summary, setSummary] = useState<BankSummary | null>(null)
  const [type, setType] = useState<'In' | 'Out'>('In')
  const [amount, setAmount] = useState('')
  const [description, setDescription] = useState('')
  const [referenceNumber, setReferenceNumber] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<BankSummary>('/api/admin/bank-transactions', { signal: controller.signal })
      .then(setSummary)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load bank ledger.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  async function createTx(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest('/api/admin/bank-transactions', {
        method: 'POST',
        body: JSON.stringify({
          transactionDate: new Date().toISOString(),
          type,
          amount: Number(amount),
          description,
          reference: referenceNumber || null,
        }),
      }, csrfToken)
      setNotice('Transaction recorded.'); setAmount(''); setDescription(''); setReferenceNumber('')
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to record transaction.')
    } finally { setSaving(false) }
  }

  async function deleteTx(id: number) {
    if (!csrfToken || !window.confirm('Delete this bank transaction?')) return
    try {
      await apiRequest<void>(`/api/admin/bank-transactions/${id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Transaction deleted.'); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed.')
    }
  }

  return (
    <AdminModuleShell activeModule="BankTransactions" title="Bank ledger" eyebrow="TREASURY" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      {summary && (
        <div className="kpi-strip" style={{ marginBottom: '16px' }}>
          <div className="kpi-box"><span>Total deposits</span><strong>{currency.format(summary.totalIn ?? 0)}</strong></div>
          <div className="kpi-box"><span>Total withdrawals</span><strong>{currency.format(summary.totalOut ?? 0)}</strong></div>
          <div className="kpi-box"><span>Current balance</span><strong>{currency.format(summary.availableBalance ?? 0)}</strong></div>
        </div>
      )}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar"><h2>Transactions ({summary?.transactions.length ?? 0})</h2></div>
          {loading ? <p className="empty-state">Loading transactions…</p> : !summary?.transactions.length ? <p className="empty-state">No bank transactions yet.</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Date</th><th>Type</th><th>Description</th><th>Ref</th><th>Amount</th><th /></tr></thead>
                <tbody>
                  {summary.transactions.map((tx) => (
                    <tr key={tx.id}>
                      <td>{formatDate(tx.transactionDate)}</td>
                      <td><span className={`badge ${tx.type === 'In' ? 'success' : 'danger'}`}>{tx.type === 'In' ? 'Deposit (In)' : 'Withdrawal (Out)'}</span></td>
                      <td>{tx.description}</td>
                      <td>{tx.reference || '—'}</td>
                      <td><strong>{currency.format(tx.amount)}</strong></td>
                      <td><button className="text-button danger-text" type="button" onClick={() => void deleteTx(tx.id)}>Delete</button></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <form className="panel admin-panel admin-form" onSubmit={(e) => void createTx(e)}>
          <div className="panel-heading"><div><span className="eyebrow">NEW ENTRY</span><h2>Record bank entry</h2></div></div>
          <div className="admin-form-grid">
            <label>Type<select value={type} onChange={(e) => setType(e.target.value === 'Out' ? 'Out' : 'In')}><option value="In">Deposit (In)</option><option value="Out">Withdrawal (Out)</option></select></label>
            <label>Amount (₹)<input type="number" step="0.01" min="0.01" required value={amount} onChange={(e) => setAmount(e.target.value)} /></label>
          </div>
          <label>Description<input required value={description} onChange={(e) => setDescription(e.target.value)} /></label>
          <label>Reference #<input value={referenceNumber} onChange={(e) => setReferenceNumber(e.target.value)} /></label>
          <button className="primary-button" type="submit" disabled={saving}>Save transaction</button>
        </form>
      </div>
    </AdminModuleShell>
  )
}

type ReportTab = 'stock' | 'sales' | 'purchases' | 'profit-loss' | 'cash-flow' | 'gst'

export function ReportsScreen({ session, onSignOut, onNavigate }: ScreenProps) {
  const staffOnly = isStaffOnly(session)
  const hasReportSub = (key: string) => {
    const mods = session.modules
    const hasGranular = mods.some((m) => m.startsWith('Report') && m !== 'Reports')
    return !hasGranular || mods.includes(key)
  }
  const availableTabs: [ReportTab, string][] = [
    ...(hasReportSub('ReportStock') ? [['stock', 'Stock'] as [ReportTab, string]] : []),
    ...(hasReportSub('ReportSales') ? [['sales', 'Sales'] as [ReportTab, string]] : []),
    ...(hasReportSub('ReportPurchases') ? [['purchases', 'Purchases'] as [ReportTab, string]] : []),
    ...(!staffOnly && hasReportSub('ReportProfitLoss') ? [['profit-loss', 'Profit & Loss'] as [ReportTab, string]] : []),
    ...(hasReportSub('ReportCashFlow') ? [['cash-flow', 'Cash Flow'] as [ReportTab, string]] : []),
    ...(session.gstEnabled && hasReportSub('ReportGst') ? [['gst', 'GST'] as [ReportTab, string]] : []),
  ]
  const [selectedTab, setTab] = useState<ReportTab>(() => availableTabs[0]?.[0] ?? 'stock')
  const tab = availableTabs.some(([k]) => k === selectedTab) ? selectedTab : (availableTabs[0]?.[0] ?? 'stock')
  const [fromDate, setFromDate] = useState(() => new Date(Date.now() - 30 * 86400000).toISOString().slice(0, 10))
  const [toDate, setToDate] = useState(() => new Date().toISOString().slice(0, 10))
  const [rows, setRows] = useState<Record<string, unknown>[]>([])
  const [cashFlow, setCashFlow] = useState<Record<string, unknown> | null>(null)
  const [loading, setLoading] = useState(availableTabs.length > 0)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (availableTabs.length === 0) return
    const controller = new AbortController()
    const query = tab === 'stock' ? '' : `?fromDate=${fromDate}&toDate=${toDate}`
    apiRequest<unknown>(`/api/admin/reports/${tab}${query}`, { signal: controller.signal })
      .then((res) => {
        if (tab === 'cash-flow') {
          setCashFlow(res as Record<string, unknown>)
          setRows([])
        } else {
          setCashFlow(null)
          setRows(Array.isArray(res) ? (res as Record<string, unknown>[]) : [])
        }
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load report.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [tab, fromDate, toDate, availableTabs.length])

  const columns = rows.length > 0 ? Object.keys(rows[0]) : []
  const exportQuery = new URLSearchParams({ tab, ...(tab !== 'stock' ? { fromDate, toDate } : {}) }).toString()

  return (
    <AdminModuleShell
      activeModule="Reports"
      title="Business reports"
      eyebrow="ANALYTICS"
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
      actions={
        availableTabs.length > 0 ? (
          <div className="row-actions">
            {tab !== 'cash-flow' && (
              <a className="secondary-button" style={{ display: 'inline-flex', alignItems: 'center' }} href={`/api/admin/reports/export?${exportQuery}`} download>Export Excel</a>
            )}
            <button className="secondary-button" type="button" onClick={() => window.print()}>Print / Save PDF</button>
          </div>
        ) : undefined
      }
    >
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      <section className="panel admin-panel">
        {availableTabs.length === 0 ? (
          <p className="empty-state">No reports are enabled on your current subscription plan.</p>
        ) : (
          <>
            <div className="tab-bar">
              {availableTabs.map(([key, label]) => (
                <button key={key} type="button" className={`tab-btn${tab === key ? ' active' : ''}`} onClick={() => { setTab(key); setLoading(true); setError(null) }}>{label}</button>
              ))}
            </div>
        {tab !== 'stock' && (
          <div className="admin-toolbar">
            <div className="admin-filters">
              <label style={{ fontSize: '0.6875rem', color: '#536174' }}>From <input type="date" value={fromDate} onChange={(e) => { setFromDate(e.target.value); setLoading(true) }} /></label>
              <label style={{ fontSize: '0.6875rem', color: '#536174' }}>To <input type="date" value={toDate} onChange={(e) => { setToDate(e.target.value); setLoading(true) }} /></label>
            </div>
          </div>
        )}
        {loading ? <p className="empty-state">Generating report…</p> : cashFlow ? (
          <div className="kpi-strip">
            {Object.entries(cashFlow).filter(([, v]) => typeof v === 'number').map(([k, v]) => (
              <div key={k} className="kpi-box"><span>{k}</span><strong>{currency.format(v as number)}</strong></div>
            ))}
          </div>
        ) : rows.length === 0 ? <p className="empty-state">No records in this period.</p> : (
          <div className="admin-table-wrap">
            <table className="admin-table">
              <thead><tr>{columns.map((c) => <th key={c}>{c}</th>)}</tr></thead>
              <tbody>
                {rows.map((row, idx) => (
                  <tr key={idx}>
                    {columns.map((c) => (
                      <td key={c}>
                        {typeof row[c] === 'number' && /amount|total|price|cost|profit|revenue|balance|value|charge/i.test(c)
                          ? currency.format(row[c] as number)
                          : String(row[c] ?? '—')}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
          </>
        )}
      </section>
    </AdminModuleShell>
  )
}
