import { useEffect, useState, type FormEvent } from 'react'
import { apiRequest, getTenantSlug } from '../api'
import { AdminModuleShell } from '../components/AdminModuleShell'
import { isStaffOnly, type ScreenProps } from '../types'

type RolePermissionItem = {
  moduleKey: string
  moduleDisplayName: string
  isEnabled: boolean
}

type RoleDto = {
  id: string
  name: string
  isBuiltIn: boolean
  userCount: number
  permissions: RolePermissionItem[]
}

type UserDto = {
  id: string
  email: string
  roleName: string | null
}

type StoreSettings = {
  storeName: string
  storeTagline: string | null
  logoUrl: string | null
  storeUrl: string | null
  whatsAppBusinessNumber: string | null
  address: string | null
  email: string | null
  businessHours: string | null
  heroEyebrow: string | null
  heroHeadline: string | null
  heroSubtext: string | null
  heroButtonText: string | null
  heroButtonLink: string | null
  heroImageUrl: string | null
  trustBarItems: string | null
  featureHighlights: string | null
  instagramUrl: string | null
  facebookUrl: string | null
  youtubeUrl: string | null
  aboutTitle: string | null
  aboutBody: string | null
  aboutImageUrl: string | null
  shippingInfo: string | null
  returnsInfo: string | null
  careInstructions: string | null
  occasionTiles: string | null
  mobileEditorialEnabled: boolean
  mobileEditorialFirstEyebrow: string | null
  mobileEditorialFirstTitle: string | null
  mobileEditorialFirstButtonText: string | null
  mobileEditorialFirstLink: string | null
  mobileEditorialFirstImageUrl: string | null
  mobileEditorialSecondEyebrow: string | null
  mobileEditorialSecondTitle: string | null
  mobileEditorialSecondButtonText: string | null
  mobileEditorialSecondLink: string | null
  mobileEditorialSecondImageUrl: string | null
  gstEnabled: boolean
  gstin: string | null
}

type MediaCleanupReport = {
  orphaned: { publicId: string; url: string }[]
  inactiveProductImages: { productImageId: number; productItemId: number; productName: string; url: string }[]
  inactiveCategoryImages: { categoryId: number; categoryName: string; url: string }[]
  inactiveBannerImages: { bannerId: number; url: string }[]
  inactiveComboImages: { comboId: number; comboName: string; url: string }[]
}

export function RolesScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [roles, setRoles] = useState<RoleDto[]>([])
  const [modules, setModules] = useState<{ key: string; displayName: string }[]>([])
  const [editingId, setEditingId] = useState<string | null>(null)
  const [name, setName] = useState('')
  const [permissions, setPermissions] = useState<RolePermissionItem[]>([])
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ roles: RoleDto[]; modules: { key: string; displayName: string }[] }>('/api/admin/roles', { signal: controller.signal })
      .then((res) => {
        setRoles(res.roles)
        setModules(res.modules)
        if (editingId === null && permissions.length === 0) {
          setPermissions(res.modules.map((m) => ({ moduleKey: m.key, moduleDisplayName: m.displayName, isEnabled: false })))
        }
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load roles.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey, editingId, permissions.length])

  function resetForm() {
    setEditingId(null)
    setName('')
    setPermissions(modules.map((m) => ({ moduleKey: m.key, moduleDisplayName: m.displayName, isEnabled: false })))
  }

  function startEdit(role: RoleDto) {
    setEditingId(role.id)
    setName(role.name)
    setPermissions(role.permissions.map((p) => ({ ...p })))
    setError(null)
    setNotice(null)
  }

  async function saveRole(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest<RoleDto>(
        editingId === null ? '/api/admin/roles' : `/api/admin/roles/${editingId}`,
        {
          method: editingId === null ? 'POST' : 'PUT',
          body: JSON.stringify(editingId === null ? { name, permissions } : { permissions }),
        },
        csrfToken,
      )
      setNotice(editingId === null ? 'Role created.' : 'Role permissions updated.')
      resetForm(); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save role.')
    } finally { setSaving(false) }
  }

  async function deleteRole(role: RoleDto) {
    if (!csrfToken || !window.confirm(`Delete role “${role.name}”?`)) return
    try {
      await apiRequest<void>(`/api/admin/roles/${role.id}`, { method: 'DELETE' }, csrfToken)
      setNotice('Role deleted.'); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete role.')
    }
  }

  return (
    <AdminModuleShell activeModule="Roles" title="Roles & access" eyebrow="ADMINISTRATION" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar">
            <h2>{roles.length} roles</h2>
            <button className="secondary-button" type="button" onClick={resetForm}>New role</button>
          </div>
          {loading ? <p className="empty-state">Loading roles…</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Role</th><th>Users</th><th>Enabled modules</th><th /></tr></thead>
                <tbody>
                  {roles.map((r) => (
                    <tr key={r.id}>
                      <td><strong>{r.name}</strong>{r.isBuiltIn && <small>Built-in</small>}</td>
                      <td>{r.userCount}</td>
                      <td>{r.permissions.filter((p) => p.isEnabled).length} / {r.permissions.length}</td>
                      <td className="row-actions">
                        <button className="text-button" type="button" onClick={() => startEdit(r)}>Edit permissions</button>
                        {!r.isBuiltIn && <button className="text-button danger-text" type="button" onClick={() => void deleteRole(r)}>Delete</button>}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <form className="panel admin-panel admin-form" onSubmit={(e) => void saveRole(e)}>
          <div className="panel-heading"><div><span className="eyebrow">{editingId === null ? 'NEW ROLE' : 'PERMISSIONS'}</span><h2>{editingId === null ? 'Create role' : `Edit ${name}`}</h2></div></div>
          {editingId === null && (
            <label>Role name<input required value={name} onChange={(e) => setName(e.target.value)} /></label>
          )}
          <div className="admin-stack" style={{ gap: '8px' }}>
            {permissions.map((perm, idx) => (
              <label key={perm.moduleKey} className="admin-check-label">
                <input
                  type="checkbox"
                  checked={perm.isEnabled}
                  onChange={(e) => setPermissions((curr) => curr.map((item, i) => i === idx ? { ...item, isEnabled: e.target.checked } : item))}
                />
                {perm.moduleDisplayName}
              </label>
            ))}
          </div>
          <div className="category-editor-actions">
            <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : editingId === null ? 'Create role' : 'Save permissions'}</button>
            {editingId !== null && <button className="secondary-button" type="button" onClick={resetForm}>Cancel</button>}
          </div>
        </form>
      </div>
    </AdminModuleShell>
  )
}

export function UsersScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [users, setUsers] = useState<UserDto[]>([])
  const [roles, setRoles] = useState<string[]>([])
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [roleName, setRoleName] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [resettingUser, setResettingUser] = useState<UserDto | null>(null)
  const [resetPasswordValue, setResetPasswordValue] = useState('')
  const [resetPasswordConfirm, setResetPasswordConfirm] = useState('')
  const [resetting, setResetting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ users: UserDto[]; roles: string[] }>('/api/admin/users', { signal: controller.signal })
      .then((res) => { setUsers(res.users); setRoles(res.roles) })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load users.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  async function assignRole(userId: string, newRole: string) {
    if (!csrfToken) return
    setError(null); setNotice(null)
    try {
      await apiRequest<void>(`/api/admin/users/${userId}/role`, {
        method: 'PUT',
        body: JSON.stringify({ roleName: newRole || null }),
      }, csrfToken)
      setNotice('User role updated.')
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update role.')
    }
  }

  async function createUser(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest('/api/admin/users', {
        method: 'POST',
        body: JSON.stringify({ email, password, roleName: roleName || null }),
      }, csrfToken)
      setNotice('User created.'); setEmail(''); setPassword(''); setRoleName('')
      setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create user.')
    } finally { setSaving(false) }
  }

  async function resetUserPassword(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !resettingUser) return
    if (resetPasswordValue !== resetPasswordConfirm) {
      setError('Passwords do not match.')
      return
    }
    setResetting(true); setError(null); setNotice(null)
    try {
      await apiRequest<void>(`/api/admin/users/${resettingUser.id}/password`, {
        method: 'PUT',
        body: JSON.stringify({ newPassword: resetPasswordValue }),
      }, csrfToken)
      setNotice(`Password reset for ${resettingUser.email}.`)
      setResettingUser(null); setResetPasswordValue(''); setResetPasswordConfirm('')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to reset password.')
    } finally { setResetting(false) }
  }

  return (
    <AdminModuleShell activeModule="Users" title="Users & role assignment" eyebrow="ADMINISTRATION" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {!resettingUser && error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <div className="admin-two-col">
        <section className="panel admin-panel">
          <div className="admin-toolbar"><h2>{users.length} users</h2></div>
          {loading ? <p className="empty-state">Loading users…</p> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Email / Username</th><th>Assigned role</th><th /></tr></thead>
                <tbody>
                  {users.map((u) => (
                    <tr key={u.id}>
                      <td><strong>{u.email}</strong></td>
                      <td>
                        <select value={u.roleName ?? ''} onChange={(e) => void assignRole(u.id, e.target.value)}>
                          <option value="">No role (pending)</option>
                          {roles.map((r) => <option key={r} value={r}>{r}</option>)}
                        </select>
                      </td>
                      <td className="row-actions">
                        <button
                          className="text-button"
                          type="button"
                          onClick={() => {
                            setResettingUser(u)
                            setResetPasswordValue('')
                            setResetPasswordConfirm('')
                            setError(null)
                          }}
                        >
                          Reset password
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
        <form className="panel admin-panel admin-form" onSubmit={(e) => void createUser(e)}>
          <div className="panel-heading"><div><span className="eyebrow">NEW USER</span><h2>Create staff account</h2></div></div>
          <label>Email / Username<input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} /></label>
          <label>Password<input type="password" required minLength={6} value={password} onChange={(e) => setPassword(e.target.value)} /></label>
          <label>Role<select value={roleName} onChange={(e) => setRoleName(e.target.value)}><option value="">No role yet</option>{roles.map((r) => <option key={r} value={r}>{r}</option>)}</select></label>
          <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Creating…' : 'Create user'}</button>
        </form>
      </div>

      {resettingUser && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <form className="modal-card admin-form" style={{ maxWidth: '420px' }} onSubmit={(e) => void resetUserPassword(e)}>
            <div className="panel-heading">
              <div><span className="eyebrow">PASSWORD RESET</span><h2>{resettingUser.email}</h2></div>
              <button className="text-button" type="button" onClick={() => { setResettingUser(null); setError(null) }}>Close ✕</button>
            </div>
            {error && <p className="notice error-notice" role="alert">{error}</p>}
            <label>New password<input type="password" required minLength={6} autoFocus value={resetPasswordValue} onChange={(e) => setResetPasswordValue(e.target.value)} /></label>
            <label>Confirm password<input type="password" required minLength={6} value={resetPasswordConfirm} onChange={(e) => setResetPasswordConfirm(e.target.value)} /></label>
            <div className="category-editor-actions">
              <button className="primary-button" type="submit" disabled={resetting}>{resetting ? 'Resetting…' : 'Reset password'}</button>
              <button className="secondary-button" type="button" onClick={() => { setResettingUser(null); setError(null) }}>Cancel</button>
            </div>
          </form>
        </div>
      )}
    </AdminModuleShell>
  )
}

function StoreSettingsEditor({
  mode,
  csrfToken,
  session,
  onSignOut,
  onNavigate,
}: ScreenProps & { mode: 'store' | 'online-store' }) {
  const isOnlineMode = mode === 'online-store'
  const [settings, setSettings] = useState<StoreSettings | null>(null)
  const [logoFile, setLogoFile] = useState<File | null>(null)
  const [heroFile, setHeroFile] = useState<File | null>(null)
  const [aboutFile, setAboutFile] = useState<File | null>(null)
  const [removeLogo, setRemoveLogo] = useState(false)
  const [removeAboutImage, setRemoveAboutImage] = useState(false)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<StoreSettings>('/api/admin/settings', { signal: controller.signal })
      .then(setSettings)
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to load settings.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [])

  function setField<K extends keyof StoreSettings>(key: K, value: StoreSettings[K]) {
    setSettings((curr) => (curr ? { ...curr, [key]: value } : curr))
  }

  async function save(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken || !settings) return
    setSaving(true); setError(null); setNotice(null)
    const body = new FormData()
    const fields: (keyof StoreSettings)[] = [
      'storeName', 'storeTagline', 'storeUrl', 'whatsAppBusinessNumber', 'address', 'email', 'businessHours',
      'heroEyebrow', 'heroHeadline', 'heroSubtext', 'heroButtonText', 'heroButtonLink', 'trustBarItems',
      'featureHighlights', 'instagramUrl', 'facebookUrl', 'youtubeUrl', 'aboutTitle', 'aboutBody',
      'shippingInfo', 'returnsInfo', 'careInstructions', 'occasionTiles',
      'mobileEditorialFirstEyebrow', 'mobileEditorialFirstTitle', 'mobileEditorialFirstButtonText', 'mobileEditorialFirstLink',
      'mobileEditorialSecondEyebrow', 'mobileEditorialSecondTitle', 'mobileEditorialSecondButtonText', 'mobileEditorialSecondLink',
    ]
    for (const f of fields) {
      const val = settings[f]
      if (val !== null && val !== undefined) body.set(f.charAt(0).toUpperCase() + f.slice(1), String(val))
    }
    body.set('MobileEditorialEnabled', String(settings.mobileEditorialEnabled))
    body.set('GstEnabled', String(settings.gstEnabled))
    if (settings.gstin) body.set('Gstin', settings.gstin)
    body.set('RemoveLogo', String(removeLogo))
    body.set('RemoveAboutImage', String(removeAboutImage))
    if (logoFile) body.set('LogoFile', logoFile)
    if (heroFile) body.set('HeroImageFile', heroFile)
    if (aboutFile) body.set('AboutImageFile', aboutFile)

    try {
      const updated = await apiRequest<StoreSettings>('/api/admin/settings', { method: 'PUT', body }, csrfToken)
      setSettings(updated)
      window.dispatchEvent(new CustomEvent('storesuite:branding-updated', {
        detail: { storeName: updated.storeName, logoUrl: updated.logoUrl, gstEnabled: updated.gstEnabled, gstin: updated.gstin },
      }))
      setLogoFile(null); setHeroFile(null); setAboutFile(null); setRemoveLogo(false); setRemoveAboutImage(false)
      setNotice('Store settings saved.')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save settings.')
    } finally { setSaving(false) }
  }

  return (
    <AdminModuleShell
      activeModule={isOnlineMode ? 'OnlineStoreSettings' : 'Settings'}
      title={isOnlineMode ? 'Online store settings' : 'Store settings'}
      eyebrow={isOnlineMode ? 'ONLINE STORE' : 'STORE & BRANDING'}
      session={session}
      onSignOut={onSignOut}
      onNavigate={onNavigate}
    >
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      {loading && <p className="notice">Loading store settings…</p>}
      {settings && (
        <form className="panel admin-panel admin-form" onSubmit={(e) => void save(e)}>
          {!isOnlineMode && (
            <>
              <h3>Brand & Contact</h3>
              <div className="admin-form-grid">
                <label>Store name<input required value={settings.storeName} onChange={(e) => setField('storeName', e.target.value)} /></label>
                <label>Tagline<input value={settings.storeTagline ?? ''} onChange={(e) => setField('storeTagline', e.target.value || null)} /></label>
                <label>WhatsApp number<input value={settings.whatsAppBusinessNumber ?? ''} onChange={(e) => setField('whatsAppBusinessNumber', e.target.value || null)} /></label>
                <label>Email<input value={settings.email ?? ''} onChange={(e) => setField('email', e.target.value || null)} /></label>
                <label>Business hours<input value={settings.businessHours ?? ''} onChange={(e) => setField('businessHours', e.target.value || null)} /></label>
              </div>
              <label>Address<textarea rows={2} value={settings.address ?? ''} onChange={(e) => setField('address', e.target.value || null)} /></label>
              <h3>GST &amp; Tax</h3>
              <div className="admin-form-grid">
                <label className="admin-check-label"><input type="checkbox" checked={settings.gstEnabled} onChange={(e) => setField('gstEnabled', e.target.checked)} /> Enable GST invoices &amp; reports</label>
                {settings.gstEnabled && (
                  <label>GSTIN<input maxLength={20} placeholder="e.g. 29ABCDE1234F1Z5" value={settings.gstin ?? ''} onChange={(e) => setField('gstin', e.target.value.toUpperCase() || null)} /></label>
                )}
              </div>
              <div>
                {settings.logoUrl && <img className="category-image-preview" src={settings.logoUrl} alt="Store logo" />}
                <label>Logo image<input type="file" accept="image/*" onChange={(e) => setLogoFile(e.target.files?.[0] ?? null)} /></label>
                {settings.logoUrl && <label className="admin-check-label"><input type="checkbox" checked={removeLogo} onChange={(e) => setRemoveLogo(e.target.checked)} /> Remove logo</label>}
              </div>
            </>
          )}
          {isOnlineMode && (
            <>
              <h3>Storefront &amp; Hero</h3>
              <div className="admin-form-grid">
                <label>Storefront URL
                  <div style={{ display: 'flex', gap: '6px', minWidth: 0 }}>
                    <input
                      style={{ flex: 1, minWidth: 0 }}
                      placeholder="https://your-storefront.vercel.app/?tenant=..."
                      value={settings.storeUrl ?? ''}
                      onChange={(e) => setField('storeUrl', e.target.value || null)}
                    />
                    <button
                      className="secondary-button"
                      type="button"
                      title="Auto-generate storefront URL for this tenant"
                      onClick={async () => {
                        setError(null)
                        try {
                          const res = await apiRequest<{ url?: string | null }>('/api/admin/settings/default-store-url')
                          if (res.url) {
                            setField('storeUrl', res.url)
                            return
                          }
                        } catch {
                          // Fall back to client-side env/localhost resolution below
                        }
                        const slug = getTenantSlug()
                        const base = (import.meta.env.VITE_STOREFRONT_URL as string | undefined)?.trim().replace(/\/+$/, '')
                          || (window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1'
                            ? 'http://localhost:5173'
                            : window.location.hostname === 'store-suite.vercel.app'
                              ? 'https://store-suite-onlinestore.vercel.app'
                              : '')
                        if (!base) {
                          setError('Add Storefront__BaseUrl (on Render) or VITE_STOREFRONT_URL (on Vercel) with your storefront site URL, or paste your storefront URL here.')
                          return
                        }
                        setField('storeUrl', `${base}/${slug ? `?tenant=${encodeURIComponent(slug)}` : ''}`)
                      }}
                    >
                      ↻ Auto
                    </button>
                  </div>
                </label>
                <div>
                  {settings.heroImageUrl && <img className="category-image-preview" src={settings.heroImageUrl} alt="Hero" />}
                  <label>Hero image<input type="file" accept="image/*" onChange={(e) => setHeroFile(e.target.files?.[0] ?? null)} /></label>
                </div>
              </div>
              <div className="admin-form-grid">
                <label>Hero eyebrow<input value={settings.heroEyebrow ?? ''} onChange={(e) => setField('heroEyebrow', e.target.value || null)} /></label>
                <label>Hero headline<input value={settings.heroHeadline ?? ''} onChange={(e) => setField('heroHeadline', e.target.value || null)} /></label>
                <label>Hero button text<input value={settings.heroButtonText ?? ''} onChange={(e) => setField('heroButtonText', e.target.value || null)} /></label>
                <label>Hero button link<input value={settings.heroButtonLink ?? ''} onChange={(e) => setField('heroButtonLink', e.target.value || null)} /></label>
              </div>
              <label>Hero subtext<textarea rows={2} value={settings.heroSubtext ?? ''} onChange={(e) => setField('heroSubtext', e.target.value || null)} /></label>
              <h3>About Section</h3>
              <label>About title<input value={settings.aboutTitle ?? ''} onChange={(e) => setField('aboutTitle', e.target.value || null)} /></label>
              <label>About body<textarea rows={3} value={settings.aboutBody ?? ''} onChange={(e) => setField('aboutBody', e.target.value || null)} /></label>
              <div>
                {settings.aboutImageUrl && <img className="category-image-preview" src={settings.aboutImageUrl} alt="About" />}
                <label>About image<input type="file" accept="image/*" onChange={(e) => setAboutFile(e.target.files?.[0] ?? null)} /></label>
                {settings.aboutImageUrl && <label className="admin-check-label"><input type="checkbox" checked={removeAboutImage} onChange={(e) => setRemoveAboutImage(e.target.checked)} /> Remove about image</label>}
              </div>
              <h3>Policies &amp; Social</h3>
              <div className="admin-form-grid">
                <label>Instagram URL<input value={settings.instagramUrl ?? ''} onChange={(e) => setField('instagramUrl', e.target.value || null)} /></label>
                <label>Facebook URL<input value={settings.facebookUrl ?? ''} onChange={(e) => setField('facebookUrl', e.target.value || null)} /></label>
                <label>YouTube URL<input value={settings.youtubeUrl ?? ''} onChange={(e) => setField('youtubeUrl', e.target.value || null)} /></label>
                <label>Trust bar items (pipe-separated)<input value={settings.trustBarItems ?? ''} onChange={(e) => setField('trustBarItems', e.target.value || null)} /></label>
              </div>
              <h3>Contact Details</h3>
              <div className="admin-form-grid">
                <label>WhatsApp number<input value={settings.whatsAppBusinessNumber ?? ''} onChange={(e) => setField('whatsAppBusinessNumber', e.target.value || null)} /></label>
                <label>Email<input value={settings.email ?? ''} onChange={(e) => setField('email', e.target.value || null)} /></label>
                <label>Business hours<input value={settings.businessHours ?? ''} onChange={(e) => setField('businessHours', e.target.value || null)} /></label>
              </div>
              <label>Address<textarea rows={2} value={settings.address ?? ''} onChange={(e) => setField('address', e.target.value || null)} /></label>
              <label>Shipping info<textarea rows={2} value={settings.shippingInfo ?? ''} onChange={(e) => setField('shippingInfo', e.target.value || null)} /></label>
              <label>Returns info<textarea rows={2} value={settings.returnsInfo ?? ''} onChange={(e) => setField('returnsInfo', e.target.value || null)} /></label>
              <label>Care instructions<textarea rows={2} value={settings.careInstructions ?? ''} onChange={(e) => setField('careInstructions', e.target.value || null)} /></label>
            </>
          )}
          {error && <p className="notice error-notice" role="alert">{error}</p>}
          {notice && <p className="notice success-notice" role="status">{notice}</p>}
          <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save settings'}</button>
          {!isOnlineMode && !isStaffOnly(session) && (
            <div style={{ marginTop: '8px', paddingTop: '14px', borderTop: '1px solid #e8ebef', display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '12px', flexWrap: 'wrap' }}>
              <div>
                <strong>Data backup</strong>
                <small style={{ display: 'block', color: '#6e7c8e' }}>Download a full JSON backup of products, batches, sales, purchases, expenses, and closings.</small>
              </div>
              <a className="secondary-button" style={{ display: 'inline-flex', alignItems: 'center' }} href="/api/admin/backup" download>Download JSON backup</a>
            </div>
          )}
        </form>
      )}
    </AdminModuleShell>
  )
}

export function SettingsScreen(props: ScreenProps) {
  return <StoreSettingsEditor {...props} mode="store" />
}

export function OnlineStoreSettingsScreen(props: ScreenProps) {
  return <StoreSettingsEditor {...props} mode="online-store" />
}

export function MediaCleanupScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [configured, setConfigured] = useState(true)
  const [report, setReport] = useState<MediaCleanupReport | null>(null)
  const [selectedOrphans, setSelectedOrphans] = useState<string[]>([])
  const [loading, setLoading] = useState(true)
  const [deleting, setDeleting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest<{ isConfigured: boolean; report: MediaCleanupReport }>('/api/admin/media-cleanup', { signal: controller.signal })
      .then((res) => { setConfigured(res.isConfigured); setReport(res.report) })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof Error ? err.message : 'Unable to scan media.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [refreshKey])

  async function deleteSelectedOrphans() {
    if (!csrfToken || selectedOrphans.length === 0) return
    if (!window.confirm(`Delete ${selectedOrphans.length} orphaned Cloudinary asset(s)?`)) return
    setDeleting(true); setError(null); setNotice(null)
    try {
      const res = await apiRequest<{ deletedCount: number }>('/api/admin/media-cleanup/delete', {
        method: 'POST',
        body: JSON.stringify({ orphanPublicIds: selectedOrphans }),
      }, csrfToken)
      setNotice(`Deleted ${res.deletedCount} image(s).`)
      setSelectedOrphans([]); setLoading(true); setRefreshKey((k) => k + 1)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Cleanup failed.')
    } finally { setDeleting(false) }
  }

  return (
    <AdminModuleShell activeModule="MediaCleanup" title="Media cleanup" eyebrow="STORAGE" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      {!configured && <p className="notice">Cloudinary is not configured in this environment.</p>}
      {loading && <p className="notice">Scanning Cloudinary assets…</p>}
      {report && (
        <section className="panel admin-panel admin-stack">
          <div className="admin-toolbar">
            <h2>Orphaned assets ({report.orphaned.length})</h2>
            <button className="primary-button" type="button" disabled={deleting || selectedOrphans.length === 0} onClick={() => void deleteSelectedOrphans()}>
              {deleting ? 'Deleting…' : `Delete selected (${selectedOrphans.length})`}
            </button>
          </div>
          {report.orphaned.length === 0 ? <p className="empty-state">No orphaned images found.</p> : (
            <div className="feedback-admin-grid">
              {report.orphaned.map((img) => {
                const checked = selectedOrphans.includes(img.publicId)
                return (
                  <label key={img.publicId} className="panel feedback-admin-card" style={{ padding: '10px', cursor: 'pointer' }}>
                    <img src={img.url} alt={img.publicId} style={{ width: '100%', aspectRatio: '1', objectFit: 'cover' }} />
                    <div className="admin-check-label" style={{ marginTop: '8px' }}>
                      <input type="checkbox" checked={checked} onChange={(e) => setSelectedOrphans((curr) => e.target.checked ? [...curr, img.publicId] : curr.filter((x) => x !== img.publicId))} />
                      <span style={{ fontSize: '0.625rem', wordBreak: 'break-all' }}>{img.publicId}</span>
                    </div>
                  </label>
                )
              })}
            </div>
          )}
        </section>
      )}
    </AdminModuleShell>
  )
}

export function AccountScreen({ csrfToken, session, onSignOut, onNavigate }: ScreenProps) {
  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  async function submit(e: FormEvent) {
    e.preventDefault()
    if (!csrfToken) return
    setSaving(true); setError(null); setNotice(null)
    try {
      await apiRequest<void>('/api/auth/change-password', {
        method: 'POST',
        body: JSON.stringify({ currentPassword, newPassword }),
      }, csrfToken)
      setNotice('Password changed successfully.')
      setCurrentPassword(''); setNewPassword('')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unable to change password.')
    } finally { setSaving(false) }
  }

  return (
    <AdminModuleShell activeModule="Account" title="My account" eyebrow="SECURITY" session={session} onSignOut={onSignOut} onNavigate={onNavigate}>
      {error && <p className="notice error-notice" role="alert">{error}</p>}
      {notice && <p className="notice success-notice" role="status">{notice}</p>}
      <form className="panel admin-panel admin-form" style={{ maxWidth: '460px' }} onSubmit={(e) => void submit(e)}>
        <div className="panel-heading"><div><span className="eyebrow">{session.username}</span><h2>Change password</h2></div></div>
        <label>Current password<input type="password" required value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} /></label>
        <label>New password<input type="password" required minLength={6} value={newPassword} onChange={(e) => setNewPassword(e.target.value)} /></label>
        <button className="primary-button" type="submit" disabled={saving}>{saving ? 'Updating…' : 'Update password'}</button>
      </form>
    </AdminModuleShell>
  )
}
