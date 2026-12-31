import { useEffect, useRef, useState } from 'react'
import jsQR from 'jsqr'

export type QrScanResult = {
  ok: boolean
  message: string
}

type QrScannerModalProps = {
  onDetected: (code: string) => QrScanResult
  onClose: () => void
}

export function QrScannerModal({ onDetected, onClose }: QrScannerModalProps) {
  const videoRef = useRef<HTMLVideoElement>(null)
  const canvasRef = useRef<HTMLCanvasElement>(null)
  const onDetectedRef = useRef(onDetected)
  const lastScanRef = useRef<{ code: string; at: number }>({ code: '', at: 0 })

  const [cameraError, setCameraError] = useState<string | null>(null)
  const [starting, setStarting] = useState(true)
  const [scanCount, setScanCount] = useState(0)
  const [feedback, setFeedback] = useState<QrScanResult | null>(null)

  useEffect(() => {
    onDetectedRef.current = onDetected
  }, [onDetected])

  useEffect(() => {
    let active = true
    let stream: MediaStream | null = null
    let rafId = 0

    async function startCamera() {
      if (!navigator.mediaDevices?.getUserMedia) {
        setCameraError('Camera access requires HTTPS and a browser that supports camera capture.')
        setStarting(false)
        return
      }

      try {
        stream = await navigator.mediaDevices.getUserMedia({
          video: { facingMode: { ideal: 'environment' } },
          audio: false,
        })
        if (!active) {
          stream.getTracks().forEach((t) => t.stop())
          return
        }

        const video = videoRef.current
        if (!video) return
        video.srcObject = stream
        await video.play()
        setStarting(false)

        const scanFrame = () => {
          if (!active) return
          const v = videoRef.current
          const canvas = canvasRef.current
          if (v && canvas && v.readyState === v.HAVE_ENOUGH_DATA && v.videoWidth > 0 && v.videoHeight > 0) {
            canvas.width = v.videoWidth
            canvas.height = v.videoHeight
            const ctx = canvas.getContext('2d', { willReadFrequently: true })
            if (ctx) {
              ctx.drawImage(v, 0, 0, canvas.width, canvas.height)
              const imageData = ctx.getImageData(0, 0, canvas.width, canvas.height)
              const result = jsQR(imageData.data, imageData.width, imageData.height, {
                inversionAttempts: 'dontInvert',
              })
              if (result?.data) {
                const code = result.data.trim()
                const now = Date.now()
                const isCooldown = lastScanRef.current.code === code && now - lastScanRef.current.at < 1500
                if (code && !isCooldown) {
                  lastScanRef.current = { code, at: now }
                  const outcome = onDetectedRef.current(code)
                  setFeedback(outcome)
                  if (outcome.ok) {
                    setScanCount((c) => c + 1)
                  }
                }
              }
            }
          }
          rafId = window.requestAnimationFrame(scanFrame)
        }

        rafId = window.requestAnimationFrame(scanFrame)
      } catch (err) {
        if (!active) return
        const message = err instanceof Error ? err.message : 'Unable to access camera.'
        setCameraError(`Camera error: ${message}. Check browser camera permissions.`)
        setStarting(false)
      }
    }

    void startCamera()

    return () => {
      active = false
      if (rafId) window.cancelAnimationFrame(rafId)
      stream?.getTracks().forEach((t) => t.stop())
    }
  }, [])

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true" style={{ zIndex: 1100 }}>
      <div className="modal-card admin-stack" style={{ maxWidth: '460px' }}>
        <div className="panel-heading">
          <div>
            <span className="eyebrow">QR SCANNER</span>
            <h2>Scan product QR codes</h2>
          </div>
          <button className="text-button" type="button" onClick={onClose}>Close ✕</button>
        </div>

        {cameraError ? (
          <p className="notice error-notice" role="alert">{cameraError}</p>
        ) : (
          <div style={{ position: 'relative', borderRadius: '8px', overflow: 'hidden', background: '#111827', minHeight: '240px' }}>
            <video
              ref={videoRef}
              playsInline
              muted
              autoPlay
              style={{ width: '100%', display: 'block', maxHeight: '340px', objectFit: 'cover' }}
            />
            <canvas ref={canvasRef} style={{ display: 'none' }} />
            {starting && (
              <div style={{ position: 'absolute', inset: 0, display: 'flex', alignItems: 'center', justifyContent: 'center', color: '#fff', fontSize: '0.875rem' }}>
                Starting camera…
              </div>
            )}
          </div>
        )}

        {feedback && (
          <p className={`notice ${feedback.ok ? 'success-notice' : 'error-notice'}`} role="status">
            {feedback.message}
          </p>
        )}

        <p style={{ margin: 0, color: '#6e7c8e', fontSize: '0.8125rem' }}>
          Scan one or more product QR codes in a row (SKU, barcode, or batch number). Tap Done when finished.
        </p>
        <div className="category-editor-actions">
          <button className="primary-button" type="button" onClick={onClose}>
            {scanCount > 0 ? `Done (${scanCount} scanned)` : 'Done'}
          </button>
        </div>
      </div>
    </div>
  )
}
