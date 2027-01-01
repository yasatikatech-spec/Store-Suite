import { useEffect, useMemo } from 'react'

type MultiPhotoPickerProps = {
  existingImages?: { url: string }[]
  onRemoveExisting?: (index: number) => void
  files: File[]
  onAddFiles: (newFiles: File[]) => void
  onRemoveFile: (index: number) => void
}

export function MultiPhotoPicker({
  existingImages = [],
  onRemoveExisting,
  files,
  onAddFiles,
  onRemoveFile,
}: MultiPhotoPickerProps) {
  const previews = useMemo(
    () => files.map((file) => ({ file, url: URL.createObjectURL(file) })),
    [files],
  )

  useEffect(() => {
    return () => {
      for (const p of previews) URL.revokeObjectURL(p.url)
    }
  }, [previews])

  return (
    <div className="admin-stack" style={{ gap: '8px' }}>
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: '8px' }}>
        <strong style={{ fontSize: '0.8125rem', color: '#435165' }}>
          Product photos ({existingImages.length + files.length})
        </strong>
        <label
          className="secondary-button"
          style={{
            display: 'inline-flex',
            alignItems: 'center',
            gap: '6px',
            cursor: 'pointer',
            padding: '0 12px',
            minHeight: '36px',
            fontSize: '0.875rem',
          }}
        >
          + Add photos
          <input
            type="file"
            multiple
            accept="image/*"
            style={{ display: 'none' }}
            onChange={(e) => {
              const chosen = Array.from(e.target.files ?? [])
              if (chosen.length > 0) onAddFiles(chosen)
              e.target.value = ''
            }}
          />
        </label>
      </div>
      {(existingImages.length > 0 || previews.length > 0) ? (
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '10px' }}>
          {existingImages.map((img, i) => (
            <div key={`${img.url}-${i}`} style={{ textAlign: 'center', width: '68px' }}>
              <img className="thumb-sm" src={img.url} alt="" style={{ width: '60px', height: '60px' }} />
              {onRemoveExisting && (
                <button
                  className="text-button danger-text"
                  type="button"
                  style={{ display: 'block', margin: '2px auto 0', fontSize: '0.6875rem' }}
                  onClick={() => onRemoveExisting(i)}
                >
                  Remove
                </button>
              )}
            </div>
          ))}
          {previews.map((p, i) => (
            <div key={`${p.file.name}-${p.file.size}-${i}`} style={{ textAlign: 'center', width: '68px' }}>
              <img
                className="thumb-sm"
                src={p.url}
                alt={p.file.name}
                title={p.file.name}
                style={{ width: '60px', height: '60px', borderColor: '#263e5e' }}
              />
              <button
                className="text-button danger-text"
                type="button"
                style={{ display: 'block', margin: '2px auto 0', fontSize: '0.6875rem' }}
                onClick={() => onRemoveFile(i)}
              >
                Remove
              </button>
            </div>
          ))}
        </div>
      ) : (
        <small style={{ color: '#6e7c8e' }}>
          You can select multiple photos at once or click “+ Add photos” again to add more.
        </small>
      )}
    </div>
  )
}
