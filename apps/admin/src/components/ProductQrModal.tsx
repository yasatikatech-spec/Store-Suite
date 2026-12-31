import { useEffect, useState } from 'react'
import QRCode from 'qrcode'
import { currency } from '../api'

export type ProductQrTarget = {
  id: number
  name: string
  sku: string
  barcode: string | null
  storefrontPrice?: number | null
}

type ProductQrModalProps = {
  product: ProductQrTarget
  onClose: () => void
}

export function ProductQrModal({ product, onClose }: ProductQrModalProps) {
  const code = (product.barcode || product.sku).trim()
  const [dataUrl, setDataUrl] = useState<string>('')
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    QRCode.toDataURL(code, { width: 280, margin: 2, errorCorrectionLevel: 'M' })
      .then((url) => {
        if (!cancelled) setDataUrl(url)
      })
      .catch(() => {
        if (!cancelled) setError('Could not generate QR code.')
      })
    return () => {
      cancelled = true
    }
  }, [code])

  function printLabel() {
    if (!dataUrl) return
    const win = window.open('', '_blank', 'width=420,height=520')
    if (!win) return
    const priceHtml = product.storefrontPrice != null
      ? `<div style="font-size:15px;font-weight:700;margin-top:4px;">${currency.format(product.storefrontPrice)}</div>`
      : ''
    win.document.write(`<!doctype html>
<html>
  <head><title>QR Label - ${product.sku}</title></head>
  <body style="font-family:-apple-system,BlinkMacSystemFont,'Inter',sans-serif;text-align:center;padding:24px;">
    <div style="display:inline-block;border:1px solid #dfe4ea;border-radius:8px;padding:18px 22px;">
      <div style="font-size:15px;font-weight:700;color:#242d3a;margin-bottom:4px;">${product.name}</div>
      <div style="font-size:12px;color:#536174;margin-bottom:10px;">SKU: ${product.sku}</div>
      <img src="${dataUrl}" alt="QR ${code}" style="width:200px;height:200px;display:block;margin:0 auto;" />
      <div style="font-size:11px;color:#6e7c8e;margin-top:8px;font-family:monospace;">${code}</div>
      ${priceHtml}
    </div>
    <script>window.onload = function () { window.print(); };</script>
  </body>
</html>`)
    win.document.close()
  }

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true" style={{ zIndex: 1100 }}>
      <div className="modal-card admin-stack" style={{ maxWidth: '420px', textAlign: 'center' }}>
        <div className="panel-heading" style={{ textAlign: 'left' }}>
          <div>
            <span className="eyebrow">PRODUCT QR CODE</span>
            <h2>{product.name}</h2>
          </div>
          <button className="text-button" type="button" onClick={onClose}>Close ✕</button>
        </div>

        {error ? (
          <p className="notice error-notice" role="alert">{error}</p>
        ) : dataUrl ? (
          <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: '8px', padding: '8px 0' }}>
            <img
              src={dataUrl}
              alt={`QR code for ${product.name}`}
              style={{ width: '220px', height: '220px', border: '1px solid #e8ebef', borderRadius: '8px', background: '#fff' }}
            />
            <div style={{ fontSize: '0.875rem', fontWeight: 600, color: '#242d3a' }}>SKU: {product.sku}</div>
            <div style={{ fontSize: '0.75rem', color: '#6e7c8e', fontFamily: 'monospace' }}>QR Value: {code}</div>
          </div>
        ) : (
          <p className="empty-state">Generating QR code…</p>
        )}

        <div className="category-editor-actions">
          {dataUrl && (
            <>
              <a className="primary-button" style={{ display: 'inline-flex', alignItems: 'center', justifyContent: 'center' }} href={dataUrl} download={`${product.sku}-qr.png`}>
                Download PNG
              </a>
              <button className="secondary-button" type="button" onClick={printLabel}>Print label</button>
            </>
          )}
          <button className="secondary-button" type="button" onClick={onClose}>Done</button>
        </div>
      </div>
    </div>
  )
}

export function ProductBulkQrModal({ products, onClose }: { products: ProductQrTarget[]; onClose: () => void }) {
  const [urls, setUrls] = useState<Record<number, string>>({})

  useEffect(() => {
    let cancelled = false
    Promise.all(
      products.map(async (p) => {
        const code = (p.barcode || p.sku).trim()
        const url = await QRCode.toDataURL(code, { width: 200, margin: 2, errorCorrectionLevel: 'M' })
        return [p.id, url] as const
      }),
    ).then((entries) => {
      if (!cancelled) setUrls(Object.fromEntries(entries))
    }).catch(() => {})
    return () => {
      cancelled = true
    }
  }, [products])

  function printAllLabels() {
    const win = window.open('', '_blank', 'width=760,height=640')
    if (!win) return
    const cards = products.map((p) => {
      const code = (p.barcode || p.sku).trim()
      const img = urls[p.id] ?? ''
      return `<div style="border:1px solid #dfe4ea;border-radius:8px;padding:12px;text-align:center;break-inside:avoid;">
        <div style="font-size:13px;font-weight:700;color:#242d3a;margin-bottom:2px;">${p.name}</div>
        <div style="font-size:11px;color:#536174;margin-bottom:6px;">SKU: ${p.sku}</div>
        ${img ? `<img src="${img}" style="width:140px;height:140px;display:block;margin:0 auto;" />` : ''}
        <div style="font-size:10px;color:#6e7c8e;margin-top:4px;font-family:monospace;">${code}</div>
      </div>`
    }).join('')
    win.document.write(`<!doctype html>
<html>
  <head><title>QR Labels</title></head>
  <body style="font-family:-apple-system,BlinkMacSystemFont,'Inter',sans-serif;padding:20px;">
    <div style="display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:14px;">${cards}</div>
    <script>window.onload = function () { window.print(); };</script>
  </body>
</html>`)
    win.document.close()
  }

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true" style={{ zIndex: 1100 }}>
      <div className="modal-card admin-stack" style={{ maxWidth: '680px' }}>
        <div className="panel-heading">
          <div>
            <span className="eyebrow">VARIANTS CREATED</span>
            <h2>{products.length} variant QR codes ready</h2>
          </div>
          <button className="text-button" type="button" onClick={onClose}>Close ✕</button>
        </div>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', gap: '12px' }}>
          {products.map((p) => (
            <div key={p.id} style={{ border: '1px solid #e8ebef', borderRadius: '8px', padding: '12px', textAlign: 'center', background: '#fafbfd' }}>
              <strong style={{ display: 'block', fontSize: '0.8125rem', color: '#242d3a' }}>{p.name}</strong>
              <small style={{ display: 'block', color: '#6e7c8e', marginBottom: '8px' }}>{p.sku}</small>
              {urls[p.id] && (
                <>
                  <img src={urls[p.id]} alt={p.name} style={{ width: '130px', height: '130px', display: 'block', margin: '0 auto 6px', borderRadius: '4px' }} />
                  <a className="text-button" href={urls[p.id]} download={`${p.sku}-qr.png`}>Download PNG</a>
                </>
              )}
            </div>
          ))}
        </div>
        <div className="category-editor-actions">
          <button className="primary-button" type="button" onClick={printAllLabels}>Print all QR labels</button>
          <button className="secondary-button" type="button" onClick={onClose}>Done</button>
        </div>
      </div>
    </div>
  )
}
