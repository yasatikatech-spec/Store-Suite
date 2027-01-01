import { useEffect, useState, type FormEvent } from 'react'
import { useCart } from './cart'
import { useWishlist } from './wishlist'
import './App.css'

const STOREFRONT_TENANT_KEY = 'storesuite_storefront_tenant'

function resolveStorefrontTenant(): string {
  const fromQuery = new URLSearchParams(window.location.search).get('tenant')?.trim().toLowerCase()
  if (fromQuery) {
    window.localStorage.setItem(STOREFRONT_TENANT_KEY, fromQuery)
    return fromQuery
  }
  return window.localStorage.getItem(STOREFRONT_TENANT_KEY) ?? ''
}

const API_BASE_URL = (import.meta.env.VITE_API_URL ?? '').replace(/\/+$/, '')

function storefrontFetch(input: RequestInfo | URL, init?: RequestInit): Promise<Response> {
  const tenantSlug = resolveStorefrontTenant()
  const headers = new Headers(init?.headers)
  if (tenantSlug) {
    headers.set('X-Tenant-Slug', tenantSlug)
  }
  const url = typeof input === 'string' && API_BASE_URL && input.startsWith('/api/')
    ? `${API_BASE_URL}${input}`
    : input
  return fetch(url, { ...init, headers })
}

type CategoryTile = {
  id: number
  name: string
  imageUrl: string | null
  isSelected: boolean
}

type ProductCard = {
  representativeId: number
  name: string
  imageUrls: string[]
  minPrice: number | null
  maxPrice: number | null
  compareAtPrice: number | null
  variantCount: number
  isOutOfStock: boolean
  isNew: boolean
  discountPercent: number | null
}

type CatalogResponse = {
  categories: CategoryTile[]
  subcategories: CategoryTile[]
  selectedCategoryName: string | null
  selectedCategoryId: number | null
  parentCategoryName: string | null
  parentCategoryId: number | null
  subcategoryGroupName: string | null
  searchTerm: string | null
  minPrice: number | null
  maxPrice: number | null
  inStockOnly: boolean
  sortBy: string
  products: ProductCard[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  hasSelection: boolean
}

type StorefrontHomeResponse = {
  settings: {
    storeName: string | null
    storeTagline: string | null
    logoUrl: string | null
    heroEyebrow: string | null
    heroHeadline: string | null
    heroSubtext: string | null
    heroButtonText: string | null
    heroButtonLink: string | null
    heroImageUrl: string | null
    address: string | null
    email: string | null
    businessHours: string | null
    whatsappBusinessNumber: string | null
    aboutTitle: string | null
    aboutBody: string | null
    aboutImageUrl: string | null
    shippingInfo: string | null
    returnsInfo: string | null
    careInstructions: string | null
  }
  banners: { imageUrl: string; linkUrl: string | null }[]
  featuredCategories: CategoryTile[]
  occasionTiles: CategoryTile[]
  newArrivals: ProductCard[]
  bestsellers: ProductCard[]
  testimonials: { productName: string; customerName: string; rating: number; comment: string }[]
  feedbackPhotos: { imageUrl: string; customerName: string | null; rating: number | null }[]
  combos: { id: number; name: string; imageUrl: string | null; comboPrice: number; savings: number }[]
  maxDiscountPercent: number | null
  socialGridImageUrls: string[]
}

type StorefrontCombo = {
  id: number
  name: string
  description: string | null
  imageUrl: string | null
  comboPrice: number
  standaloneTotal: number
  savings: number
  items: {
    id: number
    productItemId: number
    productName: string
    productImageUrl: string | null
    quantity: number
    standaloneUnitPrice: number
    alternatives: {
      productItemId: number
      productName: string
      productImageUrl: string | null
      standaloneUnitPrice: number
      priceAdjustment: number
    }[]
  }[]
}

type StorefrontProductDetails = {
  id: number
  name: string
  description: string | null
  categoryName: string
  imageUrls: string[]
  price: number | null
  compareAtPrice: number | null
  quantityInStock: number
  isOutOfStock: boolean
  attributes: { name: string; value: string | null }[]
  variants: { id: number; name: string; colorValue: string; isSelected: boolean }[]
  reviews: { customerName: string; rating: number; comment: string; createdAt: string }[]
  relatedProducts: ProductCard[]
  completeYourLook: ProductCard[]
}

const currency = new Intl.NumberFormat('en-IN', {
  style: 'currency',
  currency: 'INR',
  maximumFractionDigits: 0,
})

function CatalogPage() {
  const cart = useCart()
  const [params, setParams] = useState(() => new URLSearchParams(window.location.search))
  const [searchText, setSearchText] = useState(params.get('q') ?? '')
  const [minPrice, setMinPrice] = useState(params.get('minPrice') ?? '')
  const [maxPrice, setMaxPrice] = useState(params.get('maxPrice') ?? '')
  const [inStock, setInStock] = useState(params.get('inStock') === 'true')
  const [catalog, setCatalog] = useState<CatalogResponse | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const handlePopState = () => {
      const current = new URLSearchParams(window.location.search)
      setParams(current)
      setSearchText(current.get('q') ?? '')
      setMinPrice(current.get('minPrice') ?? '')
      setMaxPrice(current.get('maxPrice') ?? '')
      setInStock(current.get('inStock') === 'true')
      setLoading(true)
      setError(null)
    }

    window.addEventListener('popstate', handlePopState)
    return () => window.removeEventListener('popstate', handlePopState)
  }, [])

  useEffect(() => {
    const controller = new AbortController()

    storefrontFetch(`/api/storefront/catalog${params.size > 0 ? `?${params.toString()}` : ''}`, {
      signal: controller.signal,
    })
      .then(async (response) => {
        if (!response.ok) {
          throw new Error(`Catalog request failed (${response.status}).`)
        }
        return (await response.json()) as CatalogResponse
      })
      .then(setCatalog)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'The catalog could not be loaded.')
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [params])

  function navigate(next: URLSearchParams) {
    const query = next.toString()
    window.history.pushState(null, '', query ? `?${query}` : window.location.pathname)
    setLoading(true)
    setError(null)
    setParams(next)
  }

  function updateParam(key: string, value: string) {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    next.delete('page')
    navigate(next)
  }

  function submitSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    updateParam('q', searchText.trim())
  }

  function submitFilters(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const next = new URLSearchParams(params)
    if (minPrice) next.set('minPrice', minPrice)
    else next.delete('minPrice')
    if (maxPrice) next.set('maxPrice', maxPrice)
    else next.delete('maxPrice')
    if (inStock) next.set('inStock', 'true')
    else next.delete('inStock')
    next.delete('page')
    navigate(next)
  }

  function selectCategory(categoryId?: number) {
    const next = new URLSearchParams(params)
    if (categoryId === undefined) next.delete('categoryId')
    else next.set('categoryId', String(categoryId))
    next.delete('page')
    navigate(next)
  }

  function clearCatalog() {
    setSearchText('')
    setMinPrice('')
    setMaxPrice('')
    setInStock(false)
    navigate(new URLSearchParams())
  }

  function changePage(page: number) {
    const next = new URLSearchParams(params)
    if (page <= 1) next.delete('page')
    else next.set('page', String(page))
    navigate(next)
  }

  const hasSearch = Boolean(params.get('q'))
  const returnUrl = params.size > 0 ? `/?${params.toString()}` : '/'

  return (
    <div className="storefront">
      <header className="site-header">
        <a className="brand" href="/" onClick={(event) => { event.preventDefault(); clearCatalog() }}>
          <span className="brand-mark">S</span>
          <span>store_suite <small>STORE</small></span>
        </a>
        <form className="search" role="search" onSubmit={submitSearch}>
          <label className="visually-hidden" htmlFor="catalog-search">Search products</label>
          <input
            id="catalog-search"
            type="search"
            placeholder="Search the collection"
            value={searchText}
            onChange={(event) => setSearchText(event.target.value)}
          />
          <button type="submit" aria-label="Search">⌕</button>
        </form>
        <span className="header-note">Thoughtful finds, made to be yours</span>
        <CartLink count={cart.count} />
      </header>

      <main>
        <div className="eyebrow">THE COLLECTION</div>
        <div className="heading-row">
          <div>
            <h1>{catalog?.selectedCategoryName ?? (hasSearch ? `Results for “${catalog?.searchTerm ?? ''}”` : 'Shop all styles')}</h1>
            <p className="intro">Discover pieces to treasure, selected for everyday moments and special occasions.</p>
          </div>
          {catalog?.hasSelection && (
            <button className="text-button" type="button" onClick={clearCatalog}>
              Clear filters
            </button>
          )}
        </div>

        {catalog?.selectedCategoryId !== null && catalog?.selectedCategoryId !== undefined && (
          <nav className="breadcrumbs" aria-label="Breadcrumb">
            <button type="button" onClick={() => selectCategory()}>All styles</button>
            {catalog.parentCategoryId !== null && catalog.parentCategoryId !== undefined && (
              <>
                <span>/</span>
                <button type="button" onClick={() => selectCategory(catalog.parentCategoryId!)}>{catalog.parentCategoryName}</button>
              </>
            )}
            <span>/</span>
            <span aria-current="page">{catalog.selectedCategoryName}</span>
          </nav>
        )}

        {catalog && !catalog.selectedCategoryId && !hasSearch && (
          <section className="category-section" aria-label="Shop by category">
            <div className="category-grid">
              {catalog.categories.map((category) => (
                <button className="category-tile" key={category.id} type="button" onClick={() => selectCategory(category.id)}>
                  {category.imageUrl
                    ? <img src={category.imageUrl} alt="" loading="lazy" />
                    : <span className="category-initial">{category.name.slice(0, 1)}</span>}
                  <span>{category.name}</span>
                </button>
              ))}
              {catalog.categories.length === 0 && <p className="muted">No categories are available yet.</p>}
            </div>
          </section>
        )}

        {catalog?.subcategories.length ? (
          <section className="subcategory-section" aria-label="Browse subcategories">
            <h2>Explore {catalog.subcategoryGroupName} by type</h2>
            <div className="chip-row">
              {catalog.subcategories.map((category) => (
                <button
                  className={`chip${category.isSelected ? ' selected' : ''}`}
                  key={category.id}
                  type="button"
                  onClick={() => selectCategory(category.id)}
                >
                  {category.name}
                </button>
              ))}
            </div>
          </section>
        ) : null}

        {catalog?.hasSelection && (
          <section className="results-section" aria-label="Catalog results">
            <form className="filters" onSubmit={submitFilters}>
              <div className="filter-heading">
                <span className="eyebrow">REFINE</span>
                <button className="text-button" type="button" onClick={() => {
                  setMinPrice('')
                  setMaxPrice('')
                  setInStock(false)
                  const next = new URLSearchParams(params)
                  next.delete('minPrice')
                  next.delete('maxPrice')
                  next.delete('inStock')
                  next.delete('page')
                  navigate(next)
                }}>Reset</button>
              </div>
              <label>
                Min. price
                <input type="number" min="0" value={minPrice} onChange={(event) => setMinPrice(event.target.value)} />
              </label>
              <label>
                Max. price
                <input type="number" min="0" value={maxPrice} onChange={(event) => setMaxPrice(event.target.value)} />
              </label>
              <label className="stock-filter">
                <input type="checkbox" checked={inStock} onChange={(event) => setInStock(event.target.checked)} />
                In stock only
              </label>
              <button className="apply-button" type="submit">Apply filters</button>
            </form>

            <div className="product-results">
              <div className="results-toolbar">
                <span>{catalog.totalCount} {catalog.totalCount === 1 ? 'style' : 'styles'}</span>
                <label className="sort-control">
                  Sort by
                  <select value={catalog.sortBy} onChange={(event) => updateParam('sort', event.target.value)}>
                    <option value="newest">Newest</option>
                    <option value="popular">Popular</option>
                    <option value="price-low">Price: low to high</option>
                    <option value="price-high">Price: high to low</option>
                  </select>
                </label>
              </div>

              {loading && <p className="status-message" role="status">Loading the collection…</p>}
              {error && <p className="status-message error" role="alert">{error}</p>}
              {!loading && !error && catalog.products.length === 0 && (
                <p className="status-message">No styles matched. Try adjusting your search or filters.</p>
              )}
              <div className="product-grid">
                {catalog.products.map((product) => (
                  <a
                    className="product-card"
                    key={product.representativeId}
                    href={`/products/${product.representativeId}?returnUrl=${encodeURIComponent(returnUrl)}`}
                  >
                    <div className="product-image">
                      {product.imageUrls[0]
                        ? <img src={product.imageUrls[0]} alt={product.name} loading="lazy" />
                        : <span className="image-placeholder">{product.name.slice(0, 1)}</span>}
                      {product.isOutOfStock
                        ? <span className="product-badge">Out of stock</span>
                        : product.discountPercent !== null
                          ? <span className="product-badge sale-badge">{product.discountPercent}% off</span>
                          : product.isNew && <span className="product-badge">New</span>}
                    </div>
                    <div className="product-details">
                      <h2>{product.name}</h2>
                      {product.variantCount > 1 && <span className="variant-note">{product.variantCount} styles</span>}
                      <p className="price">
                        {product.compareAtPrice !== null && product.discountPercent !== null && (
                          <s>{currency.format(product.compareAtPrice)}</s>
                        )}
                        {product.minPrice !== null && product.maxPrice !== null && product.minPrice !== product.maxPrice
                          ? <>From {currency.format(product.minPrice)}</>
                          : product.minPrice !== null && currency.format(product.minPrice)}
                      </p>
                    </div>
                  </a>
                ))}
              </div>

              {catalog.totalPages > 1 && (
                <nav className="pagination" aria-label="Catalog pages">
                  <button type="button" disabled={catalog.page <= 1} onClick={() => changePage(catalog.page - 1)}>Previous</button>
                  <span>Page {catalog.page} of {catalog.totalPages}</span>
                  <button type="button" disabled={catalog.page >= catalog.totalPages} onClick={() => changePage(catalog.page + 1)}>Next</button>
                </nav>
              )}
            </div>
          </section>
        )}

        {loading && !catalog && <p className="status-message" role="status">Loading the collection…</p>}
        {error && !catalog && <p className="status-message error" role="alert">{error}</p>}
      </main>

      <footer className="site-footer">
        <span>store_suite</span>
        <span>Made with care, chosen by you.</span>
      </footer>
    </div>
  )
}

function ProductRecommendations({
  title,
  products,
  returnUrl,
}: {
  title: string
  products: ProductCard[]
  returnUrl: string
}) {
  if (products.length === 0) return null

  return (
    <section className="recommendations">
      <h2>{title}</h2>
      <div className="recommendation-grid">
        {products.map((product) => (
          <a
            className="recommendation-card"
            key={product.representativeId}
            href={`/products/${product.representativeId}?returnUrl=${encodeURIComponent(returnUrl)}`}
          >
            {product.imageUrls[0]
              ? <img src={product.imageUrls[0]} alt="" loading="lazy" />
              : <span className="image-placeholder">{product.name.slice(0, 1)}</span>}
            <strong>{product.name}</strong>
            {product.minPrice !== null && <span>{currency.format(product.minPrice)}</span>}
          </a>
        ))}
      </div>
    </section>
  )
}

function HomePage() {
  const cart = useCart()
  const wishlist = useWishlist()
  const [home, setHome] = useState<StorefrontHomeResponse | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    storefrontFetch('/api/storefront/home', { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error(`Home page request failed (${response.status}).`)
        return (await response.json()) as StorefrontHomeResponse
      })
      .then(setHome)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'Store content could not be loaded.')
      })
    return () => controller.abort()
  }, [])

  const heroImage = home?.settings.heroImageUrl ?? home?.banners[0]?.imageUrl
  const heroTitle = home?.settings.heroHeadline || home?.settings.storeName || 'Thoughtful finds, made to be yours'

  return (
    <div className="storefront">
      <header className="site-header home-header">
        <a className="brand" href="/">
          {home?.settings.logoUrl
            ? <img className="brand-logo" src={home.settings.logoUrl} alt="" />
            : <span className="brand-mark">S</span>}
          <span>{home?.settings.storeName || 'store_suite'} <small>STORE</small></span>
        </a>
        <nav className="home-nav" aria-label="Main navigation">
          <a href="/catalog">Shop</a>
          <a href="/offers">Offers</a>
          <a href="/combos">Combos</a>
          <a href="/about">About</a>
          <a href="/contact">Contact</a>
          <a href="/feedback">Share</a>
        </nav>
        <div className="header-actions"><WishlistLink count={wishlist.count} /><CartLink count={cart.count} /></div>
      </header>
      <main>
        {error && <p className="status-message error" role="alert">{error}</p>}
        {!home && !error && <p className="status-message" role="status">Loading the store…</p>}
        {home && (
          <>
            <section className="home-hero" style={heroImage ? { backgroundImage: `linear-gradient(90deg, rgba(38, 28, 22, .72), rgba(38, 28, 22, .08)), url("${heroImage}")` } : undefined}>
              <div>
                <span className="eyebrow">{home.settings.heroEyebrow || 'CURATED FOR YOU'}</span>
                <h1>{heroTitle}</h1>
                <p>{home.settings.heroSubtext || home.settings.storeTagline || 'Discover pieces to treasure, selected for everyday moments and special occasions.'}</p>
                <a className="apply-button home-hero-button" href={home.settings.heroButtonLink || '/catalog'}>
                  {home.settings.heroButtonText || 'Shop the collection'}
                </a>
              </div>
              {home.maxDiscountPercent !== null && (
                <a className="home-discount" href="/offers">Save up to {home.maxDiscountPercent}% <span>Explore offers →</span></a>
              )}
            </section>
            {home.featuredCategories.length > 0 && (
              <section className="home-section">
                <div className="home-section-heading"><span className="eyebrow">FIND YOUR FAVORITES</span><h2>Shop by category</h2></div>
                <div className="category-grid">
                  {home.featuredCategories.map((category) => (
                    <a className="category-tile" key={category.id} href={`/catalog?categoryId=${category.id}`}>
                      {category.imageUrl ? <img src={category.imageUrl} alt="" loading="lazy" /> : <span className="category-initial">{category.name.slice(0, 1)}</span>}
                      <span>{category.name}</span>
                    </a>
                  ))}
                </div>
              </section>
            )}
            {home.occasionTiles.length > 0 && (
              <section className="home-section occasion-section">
                <div className="home-section-heading"><span className="eyebrow">MADE FOR THE MOMENT</span><h2>Shop by occasion</h2></div>
                <div className="chip-row">
                  {home.occasionTiles.map((occasion) => <a className="chip" key={`${occasion.id}-${occasion.name}`} href={`/catalog?categoryId=${occasion.id}`}>{occasion.name}</a>)}
                </div>
              </section>
            )}
            <ProductRecommendations title="New arrivals" products={home.newArrivals} returnUrl="/catalog" />
            <ProductRecommendations title="Bestsellers" products={home.bestsellers} returnUrl="/catalog" />
            {home.combos.length > 0 && (
              <section className="home-section">
                <div className="home-section-heading"><span className="eyebrow">BUNDLED WITH CARE</span><h2>Curated combos</h2></div>
                <div className="home-combo-grid">
                  {home.combos.map((combo) => (
                    <a className="home-combo-card" href={`/combos/${combo.id}`} key={combo.id}>
                      {combo.imageUrl ? <img src={combo.imageUrl} alt="" loading="lazy" /> : <span className="category-initial">{combo.name.slice(0, 1)}</span>}
                      <strong>{combo.name}</strong>
                      <span>{currency.format(combo.comboPrice)}{combo.savings > 0 && ` · Save ${currency.format(combo.savings)}`}</span>
                    </a>
                  ))}
                </div>
              </section>
            )}
            {home.testimonials.length > 0 && (
              <section className="home-section testimonial-section">
                <div className="home-section-heading"><span className="eyebrow">KIND WORDS</span><h2>Loved by our customers</h2></div>
                <div className="testimonial-grid">
                  {home.testimonials.map((review, index) => (
                    <article className="testimonial-card" key={`${review.customerName}-${index}`}>
                      <span className="testimonial-stars" aria-label={`${review.rating} out of 5 stars`}>{'★'.repeat(review.rating)}</span>
                      <p>{review.comment}</p>
                      <strong>{review.customerName}</strong>
                      <small>{review.productName}</small>
                    </article>
                  ))}
                </div>
              </section>
            )}
            {home.feedbackPhotos.length > 0 && (
              <section className="home-section">
                <div className="home-section-heading"><span className="eyebrow">REAL MOMENTS</span><h2>Shared by you</h2></div>
                <div className="feedback-photo-grid">
                  {home.feedbackPhotos.map((photo, index) => <img src={photo.imageUrl} alt={photo.customerName ? `Shared by ${photo.customerName}` : 'Customer shared photo'} key={`${photo.imageUrl}-${index}`} loading="lazy" />)}
                </div>
              </section>
            )}
          </>
        )}
      </main>
      <footer className="site-footer">
        <span>{home?.settings.storeName || 'store_suite'}</span>
        <span>{home?.settings.address || home?.settings.email || 'Made with care, chosen by you.'}</span>
        <span>{home?.settings.businessHours}</span>
      </footer>
    </div>
  )
}

function OffersPage() {
  const cart = useCart()
  const [offers, setOffers] = useState<ProductCard[]>([])
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    storefrontFetch('/api/storefront/offers', { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error(`Offers request failed (${response.status}).`)
        return (await response.json()) as ProductCard[]
      })
      .then(setOffers)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'Offers could not be loaded.')
      })
    return () => controller.abort()
  }, [])

  return (
    <div className="storefront">
      <header className="site-header detail-header"><a className="brand" href="/">store_suite <small>STORE</small></a><a href="/catalog">Shop all</a><CartLink count={cart.count} /></header>
      <main>
        <span className="eyebrow">LIMITED-TIME SAVINGS</span>
        <h1>Special offers</h1>
        <p className="intro">Current discounts, calculated from live product prices.</p>
        {error && <p className="status-message error" role="alert">{error}</p>}
        {!error && offers.length === 0
          ? <p className="status-message">There are no active offers right now.</p>
          : <div className="product-grid offers-grid">
            {offers.map((product) => (
              <a className="product-card" key={product.representativeId} href={`/products/${product.representativeId}?returnUrl=${encodeURIComponent('/offers')}`}>
                <div className="product-image">
                  {product.imageUrls[0] ? <img src={product.imageUrls[0]} alt={product.name} loading="lazy" /> : <span className="image-placeholder">{product.name.slice(0, 1)}</span>}
                  {product.discountPercent !== null && <span className="product-badge sale-badge">{product.discountPercent}% off</span>}
                </div>
                <div className="product-details"><h2>{product.name}</h2><p className="price">{product.minPrice !== null && currency.format(product.minPrice)}{product.compareAtPrice !== null && <s>{currency.format(product.compareAtPrice)}</s>}</p></div>
              </a>
            ))}
          </div>}
      </main>
      <footer className="site-footer"><span>store_suite</span><a href="/">Home</a></footer>
    </div>
  )
}

function CombosPage({ comboId }: { comboId?: number }) {
  const cart = useCart()
  const [combos, setCombos] = useState<StorefrontCombo[]>([])
  const [combo, setCombo] = useState<StorefrontCombo | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    const endpoint = comboId ? `/api/storefront/combos/${comboId}` : '/api/storefront/combos'
    storefrontFetch(endpoint, { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error(response.status === 404 ? 'This combo is no longer available.' : `Combos request failed (${response.status}).`)
        return await response.json() as StorefrontCombo | StorefrontCombo[]
      })
      .then((result) => {
        if (Array.isArray(result)) setCombos(result)
        else setCombo(result)
      })
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'Combos could not be loaded.')
      })
    return () => controller.abort()
  }, [comboId])

  return (
    <div className="storefront">
      <header className="site-header detail-header"><a className="brand" href="/">store_suite <small>STORE</small></a><a href="/catalog">Shop all</a><CartLink count={cart.count} /></header>
      <main>
        <span className="eyebrow">CURATED BUNDLES</span>
        <h1>{combo ? combo.name : 'Product combos'}</h1>
        {error && <p className="status-message error" role="alert">{error}</p>}
        {comboId && combo && (
          <section className="combo-detail">
            {combo.imageUrl && <img src={combo.imageUrl} alt={combo.name} />}
            <div>
              {combo.description && <p className="intro">{combo.description}</p>}
              <p className="combo-price">{currency.format(combo.comboPrice)} {combo.savings > 0 && <span>Save {currency.format(combo.savings)}</span>}</p>
              <ul>{combo.items.map((item) => <li key={item.id}>{item.productName} × {item.quantity}</li>)}</ul>
              <a className="apply-button combo-buy-button" href={`/cart?comboId=${combo.id}`}>Buy this combo</a>
            </div>
          </section>
        )}
        {!comboId && !error && (
          <div className="home-combo-grid combo-list">
            {combos.map((item) => (
              <a className="home-combo-card" href={`/combos/${item.id}`} key={item.id}>
                {item.imageUrl ? <img src={item.imageUrl} alt="" loading="lazy" /> : <span className="category-initial">{item.name.slice(0, 1)}</span>}
                <strong>{item.name}</strong>
                <span>{currency.format(item.comboPrice)}{item.savings > 0 && ` · Save ${currency.format(item.savings)}`}</span>
              </a>
            ))}
            {combos.length === 0 && <p className="status-message">There are no active combos right now.</p>}
          </div>
        )}
      </main>
      <footer className="site-footer"><span>store_suite</span><a href="/combos">All combos</a></footer>
    </div>
  )
}

function ContactPage() {
  const [settings, setSettings] = useState<StorefrontHomeResponse['settings'] | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    storefrontFetch('/api/storefront/contact', { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error(`Contact information request failed (${response.status}).`)
        return (await response.json()) as StorefrontHomeResponse['settings']
      })
      .then(setSettings)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'Contact information could not be loaded.')
      })
    return () => controller.abort()
  }, [])

  return (
    <div className="storefront">
      <header className="site-header detail-header"><a className="brand" href="/">store_suite <small>STORE</small></a><a href="/catalog">Shop</a></header>
      <main>
        <span className="eyebrow">WE’RE HERE TO HELP</span>
        <h1>Contact us</h1>
        {error && <p className="status-message error" role="alert">{error}</p>}
        {!settings && !error && <p className="status-message" role="status">Loading contact information…</p>}
        {settings && (
          <div className="contact-layout">
            <section className="contact-card">
              <h2>{settings.storeName || 'store_suite'}</h2>
              {settings.address && <p><strong>Address</strong><span>{settings.address}</span></p>}
              {settings.email && <p><strong>Email</strong><a href={`mailto:${settings.email}`}>{settings.email}</a></p>}
              {settings.whatsappBusinessNumber && <p><strong>WhatsApp</strong><a href={`https://wa.me/${settings.whatsappBusinessNumber}`} target="_blank" rel="noreferrer">{settings.whatsappBusinessNumber}</a></p>}
              {settings.businessHours && <p><strong>Business hours</strong><span>{settings.businessHours}</span></p>}
            </section>
            {(settings.shippingInfo || settings.returnsInfo || settings.careInstructions) && (
              <section className="contact-policies">
                {settings.shippingInfo && <article><h2>Shipping</h2><p>{settings.shippingInfo}</p></article>}
                {settings.returnsInfo && <article><h2>Returns</h2><p>{settings.returnsInfo}</p></article>}
                {settings.careInstructions && <article><h2>Care instructions</h2><p>{settings.careInstructions}</p></article>}
              </section>
            )}
          </div>
        )}
      </main>
      <footer className="site-footer"><span>store_suite</span><a href="/">Home</a></footer>
    </div>
  )
}

function AboutPage() {
  const [settings, setSettings] = useState<StorefrontHomeResponse['settings'] | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    storefrontFetch('/api/storefront/contact', { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error(`About information request failed (${response.status}).`)
        return (await response.json()) as StorefrontHomeResponse['settings']
      })
      .then(setSettings)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'About information could not be loaded.')
      })
    return () => controller.abort()
  }, [])

  return (
    <div className="storefront">
      <header className="site-header detail-header"><a className="brand" href="/">store_suite <small>STORE</small></a><a href="/catalog">Shop</a></header>
      <main>
        <span className="eyebrow">OUR STORY</span>
        <h1>{settings?.aboutTitle || 'About us'}</h1>
        {error && <p className="status-message error" role="alert">{error}</p>}
        {!settings && !error && <p className="status-message" role="status">Loading our story…</p>}
        {settings && (
          <section className="about-content">
            {settings.aboutImageUrl && <img src={settings.aboutImageUrl} alt="" />}
            <div>{settings.aboutBody ? <p>{settings.aboutBody}</p> : <p>{settings.storeTagline || 'Thoughtful finds, made to be yours.'}</p>}</div>
          </section>
        )}
      </main>
      <footer className="site-footer"><span>store_suite</span><a href="/">Home</a></footer>
    </div>
  )
}

function CustomerFeedbackPage({ wallOnly = false }: { wallOnly?: boolean }) {
  const [photo, setPhoto] = useState<File | null>(null)
  const [customerName, setCustomerName] = useState('')
  const [rating, setRating] = useState(5)
  const [message, setMessage] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [photos, setPhotos] = useState<{ imageUrl: string; customerName: string | null; rating: number | null }[]>([])
  const [previewUrl, setPreviewUrl] = useState<string | null>(null)

  useEffect(() => {
    if (!photo) return
    const reader = new FileReader()
    reader.onload = () => {
      if (typeof reader.result === 'string') setPreviewUrl(reader.result)
    }
    reader.onerror = () => setError('The selected photo could not be previewed.')
    reader.readAsDataURL(photo)
    return () => reader.abort()
  }, [photo])

  useEffect(() => {
    if (!wallOnly) return
    const controller = new AbortController()
    storefrontFetch('/api/storefront/customer-feedback/wall', { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error(`Photo wall request failed (${response.status}).`)
        return (await response.json()) as typeof photos
      })
      .then(setPhotos)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'Customer photos could not be loaded.')
      })
    return () => controller.abort()
  }, [wallOnly])

  async function submitPhoto(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = event.currentTarget
    if (!photo) {
      setError('Choose a photo before submitting.')
      return
    }

    setSubmitting(true)
    setError(null)
    setMessage(null)
    try {
      const tokenResponse = await storefrontFetch('/api/auth/antiforgery', { credentials: 'include' })
      if (!tokenResponse.ok) throw new Error(`Could not prepare upload (${tokenResponse.status}).`)
      const token = (await tokenResponse.json()) as { requestToken: string }
      const formData = new FormData()
      formData.set('Photo', photo)
      formData.set('CustomerName', customerName)
      formData.set('Rating', String(rating))
      const response = await storefrontFetch('/api/storefront/customer-feedback/photos', {
        method: 'POST',
        credentials: 'include',
        headers: { 'X-XSRF-TOKEN': token.requestToken },
        body: formData,
      })
      const result = await response.json() as { message?: string; detail?: string; title?: string }
      if (!response.ok) throw new Error(result.detail ?? result.title ?? `Photo upload failed (${response.status}).`)
      setMessage(result.message ?? 'Thanks for sharing your photo!')
      setPhoto(null)
      setPreviewUrl(null)
      setCustomerName('')
      form.reset()
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Photo upload failed.')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="storefront">
      <header className="site-header detail-header"><a className="brand" href="/">store_suite <small>STORE</small></a><a href="/catalog">Shop</a></header>
      <main>
        <span className="eyebrow">CUSTOMER MOMENTS</span>
        <h1>{wallOnly ? 'Shared by you' : 'Share your photo'}</h1>
        <p className="intro">Share a photo and a rating with our community. Photos appear on the wall after they are featured by our team.</p>
        {!wallOnly && (
          <form className="feedback-upload-form" onSubmit={submitPhoto}>
            <label>Photo<input type="file" accept="image/*" required onChange={(event) => {
              setPreviewUrl(null)
              setError(null)
              setPhoto(event.target.files?.[0] ?? null)
            }} /></label>
            {previewUrl && <img className="feedback-preview" src={previewUrl} alt="Selected photo preview" />}
            <label>Your name (optional)<input maxLength={200} value={customerName} onChange={(event) => setCustomerName(event.target.value)} /></label>
            <label>
              Rating
              <select value={rating} onChange={(event) => setRating(Number(event.target.value))}>
                {[5, 4, 3, 2, 1].map((value) => <option key={value} value={value}>{value} star{value === 1 ? '' : 's'}</option>)}
              </select>
            </label>
            <button className="apply-button" type="submit" disabled={submitting}>{submitting ? 'Uploading…' : 'Share photo'}</button>
          </form>
        )}
        {message && <p className="status-message" role="status">{message}</p>}
        {error && <p className="status-message error" role="alert">{error}</p>}
        {wallOnly && (
          <div className="feedback-photo-grid feedback-wall">
            {photos.map((item, index) => <figure key={`${item.imageUrl}-${index}`}><img src={item.imageUrl} alt={item.customerName ? `Shared by ${item.customerName}` : 'Customer shared photo'} loading="lazy" /><figcaption>{item.customerName || 'A happy customer'}{item.rating && ` · ${'★'.repeat(item.rating)}`}</figcaption></figure>)}
            {photos.length === 0 && !error && <p className="status-message">No customer photos have been featured yet.</p>}
          </div>
        )}
      </main>
      <footer className="site-footer"><span>store_suite</span><a href="/feedback/wall">See customer photos</a></footer>
    </div>
  )
}

function ProductDetailsPage({ productId }: { productId: number }) {
  const cart = useCart()
  const wishlist = useWishlist()
  const [product, setProduct] = useState<StorefrontProductDetails | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)
  const [quantity, setQuantity] = useState(1)
  const [cartMessage, setCartMessage] = useState<string | null>(null)
  const [reviewName, setReviewName] = useState('')
  const [reviewRating, setReviewRating] = useState(5)
  const [reviewComment, setReviewComment] = useState('')
  const [reviewHoneypot, setReviewHoneypot] = useState('')
  const [stockContact, setStockContact] = useState('')
  const [submissionMessage, setSubmissionMessage] = useState<string | null>(null)
  const [submissionError, setSubmissionError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const returnUrl = detailsReturnUrl && detailsReturnUrl.startsWith('/') && !detailsReturnUrl.startsWith('//')
    ? detailsReturnUrl
    : '/'

  useEffect(() => {
    const controller = new AbortController()
    storefrontFetch(`/api/storefront/products/${productId}`, { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error(response.status === 404 ? 'This product is no longer available.' : `Product request failed (${response.status}).`)
        return (await response.json()) as StorefrontProductDetails
      })
      .then(setProduct)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'The product could not be loaded.')
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [productId])

  function addToCart() {
    if (!product) return
    const result = cart.add(product, quantity)
    setCartMessage(result ?? `${product.name} added to cart.`)
  }

  async function submitProductForm(
    endpoint: string,
    body: Record<string, string | number>,
  ) {
    setSubmissionMessage(null)
    setSubmissionError(null)
    setSubmitting(true)
    try {
      const tokenResponse = await storefrontFetch('/api/auth/antiforgery', { credentials: 'include' })
      if (!tokenResponse.ok) throw new Error(`Could not prepare submission (${tokenResponse.status}).`)
      const token = (await tokenResponse.json()) as { requestToken: string }
      const response = await storefrontFetch(endpoint, {
        method: 'POST',
        credentials: 'include',
        headers: {
          'Content-Type': 'application/json',
          'X-XSRF-TOKEN': token.requestToken,
        },
        body: JSON.stringify(body),
      })
      const payload = (await response.json()) as { message?: string; detail?: string; title?: string }
      if (!response.ok) throw new Error(payload.detail ?? payload.title ?? `Submission failed (${response.status}).`)
      setSubmissionMessage(payload.message ?? 'Your request was submitted.')
      return true
    } catch (requestError) {
      setSubmissionError(requestError instanceof Error ? requestError.message : 'Submission failed.')
      return false
    } finally {
      setSubmitting(false)
    }
  }

  async function submitReview(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const submitted = await submitProductForm(`/api/storefront/products/${productId}/reviews`, {
      customerName: reviewName,
      rating: reviewRating,
      comment: reviewComment,
      honeypot: reviewHoneypot,
    })
    if (submitted) {
      setReviewName('')
      setReviewComment('')
      setReviewHoneypot('')
    }
  }

  async function requestStockNotification(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const submitted = await submitProductForm(`/api/storefront/products/${productId}/stock-notifications`, {
      contact: stockContact,
    })
    if (submitted) setStockContact('')
  }

  return (
    <div className="storefront">
      <header className="site-header detail-header">
        <a className="brand" href="/">
          <span className="brand-mark">S</span>
          <span>store_suite <small>STORE</small></span>
        </a>
        <a className="back-to-shop" href={returnUrl}>← Back to shop</a>
        <div className="header-actions"><WishlistLink count={wishlist.count} /><CartLink count={cart.count} /></div>
      </header>
      <main>
        <nav className="breadcrumbs" aria-label="Breadcrumb"><a href="/">Shop</a><span>/</span><span>{product?.categoryName ?? 'Product'}</span></nav>
        {loading && <p className="status-message" role="status">Loading product…</p>}
        {error && <p className="status-message error" role="alert">{error}</p>}
        {product && (
          <>
            <section className="product-detail">
              <div className="detail-gallery">
                {product.imageUrls.length > 0
                  ? product.imageUrls.map((image, index) => <img key={`${image}-${index}`} src={image} alt={`${product.name} ${index + 1}`} />)
                  : <div className="detail-placeholder">{product.name.slice(0, 1)}</div>}
              </div>
              <div className="detail-information">
                <span className="eyebrow">{product.categoryName}</span>
                <h1>{product.name}</h1>
                <p className="detail-price">
                  {product.price !== null ? currency.format(product.price) : 'Price unavailable'}
                  {product.compareAtPrice !== null && product.compareAtPrice > (product.price ?? 0)
                    && <s>{currency.format(product.compareAtPrice)}</s>}
                </p>
                <button
                  className="wishlist-toggle"
                  type="button"
                  aria-pressed={wishlist.has(product.id)}
                  onClick={() => setCartMessage(wishlist.toggle({
                    id: product.id,
                    name: product.name,
                    imageUrl: product.imageUrls[0] ?? null,
                    price: product.price,
                  }) ?? (wishlist.has(product.id) ? 'Removed from your wishlist.' : 'Saved to your wishlist.'))}
                >
                  {wishlist.has(product.id) ? '♥ Saved to wishlist' : '♡ Save to wishlist'}
                </button>
                {product.description && <p className="detail-description">{product.description}</p>}
                {product.attributes.length > 0 && (
                  <dl className="detail-attributes">
                    {product.attributes.map((attribute) => (
                      <div key={attribute.name}>
                        <dt>{attribute.name}</dt>
                        <dd>{attribute.value || '—'}</dd>
                      </div>
                    ))}
                  </dl>
                )}
                {product.variants.length > 0 && (
                  <div className="variant-picker">
                    <span>Style</span>
                    <div className="variant-options">
                      {product.variants.map((variant) => (
                        <a
                          key={variant.id}
                          className={variant.isSelected ? 'variant-option selected' : 'variant-option'}
                          href={`/products/${variant.id}`}
                          aria-current={variant.isSelected ? 'page' : undefined}
                        >
                          {variant.colorValue}
                        </a>
                      ))}
                    </div>
                  </div>
                )}
                <p className={product.isOutOfStock ? 'stock-status unavailable' : 'stock-status'}>
                  {product.isOutOfStock ? 'Currently out of stock' : `${product.quantityInStock} available`}
                </p>
                {product.isOutOfStock && (
                  <form className="stock-notification-form" onSubmit={requestStockNotification}>
                    <label>
                      WhatsApp number for a restock message
                      <input
                        type="tel"
                        required
                        maxLength={30}
                        value={stockContact}
                        onChange={(event) => setStockContact(event.target.value)}
                      />
                    </label>
                    <button className="apply-button" type="submit" disabled={submitting}>
                      {submitting ? 'Sending…' : 'Notify me when available'}
                    </button>
                  </form>
                )}
                <div className="detail-purchase">
                  <label>
                    Quantity
                    <input
                      type="number"
                      min="1"
                      max={product.quantityInStock}
                      value={quantity}
                      onChange={(event) => {
                        const nextQuantity = Number(event.target.value)
                        if (Number.isInteger(nextQuantity) && nextQuantity > 0) setQuantity(nextQuantity)
                      }}
                    />
                  </label>
                  <button
                    className="apply-button"
                    type="button"
                    disabled={product.isOutOfStock || product.price === null}
                    onClick={addToCart}
                  >
                    Add to cart
                  </button>
                </div>
                {cartMessage && <p className="cart-message" role="status">{cartMessage}</p>}
                {cart.error && <p className="status-message error" role="alert">{cart.error}</p>}
              </div>
            </section>
            <section className="review-section">
              <h2>Customer reviews</h2>
              {product.reviews.length === 0
                ? <p className="muted">No approved reviews yet.</p>
                : product.reviews.map((review, index) => (
                  <article className="review-card" key={`${review.customerName}-${review.createdAt}-${index}`}>
                    <div className="review-heading"><strong>{review.customerName}</strong><span>{'★'.repeat(review.rating)}</span></div>
                    <p>{review.comment}</p>
                    <time dateTime={review.createdAt}>{new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium' }).format(new Date(review.createdAt))}</time>
                  </article>
                ))}
              <form className="review-form" onSubmit={submitReview}>
                <h3>Write a review</h3>
                <label>Name<input required maxLength={100} value={reviewName} onChange={(event) => setReviewName(event.target.value)} /></label>
                <label>
                  Rating
                  <select value={reviewRating} onChange={(event) => setReviewRating(Number(event.target.value))}>
                    {[5, 4, 3, 2, 1].map((rating) => <option key={rating} value={rating}>{rating} star{rating === 1 ? '' : 's'}</option>)}
                  </select>
                </label>
                <label>Review<textarea required maxLength={1000} rows={4} value={reviewComment} onChange={(event) => setReviewComment(event.target.value)} /></label>
                <label className="review-honeypot" aria-hidden="true">
                  Leave this field empty
                  <input tabIndex={-1} autoComplete="off" value={reviewHoneypot} onChange={(event) => setReviewHoneypot(event.target.value)} />
                </label>
                <button className="apply-button" type="submit" disabled={submitting}>{submitting ? 'Sending…' : 'Submit review'}</button>
              </form>
              {submissionMessage && <p className="status-message" role="status">{submissionMessage}</p>}
              {submissionError && <p className="status-message error" role="alert">{submissionError}</p>}
            </section>
            <ProductRecommendations title="You may also like" products={product.relatedProducts} returnUrl={returnUrl} />
            <ProductRecommendations title="Complete your look" products={product.completeYourLook} returnUrl={returnUrl} />
          </>
        )}
      </main>
      <footer className="site-footer"><span>store_suite</span><span>Made with care, chosen by you.</span></footer>
    </div>
  )
}

function CartLink({ count }: { count: number }) {
  return <a className="cart-link" href="/cart">Cart{count > 0 ? ` (${count})` : ''}</a>
}

function WishlistLink({ count }: { count: number }) {
  return <a className="wishlist-link" href="/wishlist">Wishlist{count > 0 ? ` (${count})` : ''}</a>
}

function WishlistPage() {
  const wishlist = useWishlist()
  const cart = useCart()
  const [products, setProducts] = useState<StorefrontProductDetails[]>([])
  const [error, setError] = useState<string | null>(null)
  const [loaded, setLoaded] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    Promise.all(wishlist.items.map(async (item) => {
      const response = await storefrontFetch(`/api/storefront/products/${item.id}`, { signal: controller.signal })
      if (response.status === 404) return null
      if (!response.ok) throw new Error(`Wishlist product request failed (${response.status}).`)
      return await response.json() as StorefrontProductDetails
    }))
      .then((items) => {
        setProducts(items.filter((item): item is StorefrontProductDetails => item !== null))
        setLoaded(true)
      })
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setError(requestError instanceof Error ? requestError.message : 'The wishlist could not be loaded.')
        setLoaded(true)
      })
    return () => controller.abort()
  }, [wishlist.items])

  return (
    <div className="storefront">
      <header className="site-header detail-header"><a className="brand" href="/">store_suite <small>STORE</small></a><a href="/catalog">Shop</a><CartLink count={cart.count} /></header>
      <main>
        <span className="eyebrow">SAVED FOR LATER</span>
        <h1>Your wishlist</h1>
        {wishlist.error && <p className="status-message error" role="alert">{wishlist.error}<button className="text-button" type="button" onClick={wishlist.clear}>Clear wishlist</button></p>}
        {error && <p className="status-message error" role="alert">{error}</p>}
        {wishlist.items.length === 0 && loaded ? <p className="status-message">Your wishlist is empty.</p> : (
          !loaded ? <p className="status-message" role="status">Loading saved items…</p> :
          <div className="product-grid">
            {products.map((product) => (
              <article className="wishlist-card" key={product.id}>
                <a className="product-card" href={`/products/${product.id}`}>
                  <div className="product-image">{product.imageUrls[0] ? <img src={product.imageUrls[0]} alt={product.name} loading="lazy" /> : <span className="image-placeholder">{product.name.slice(0, 1)}</span>}</div>
                  <div className="product-details"><h2>{product.name}</h2><p className="price">{product.price !== null && currency.format(product.price)}</p></div>
                </a>
                <button className="text-button" type="button" onClick={() => wishlist.remove(product.id)}>Remove</button>
              </article>
            ))}
            {products.length === 0 && !error && <p className="status-message">Saved items are no longer available.</p>}
          </div>
        )}
      </main>
      <footer className="site-footer"><span>store_suite</span><a href="/">Home</a></footer>
    </div>
  )
}

type CheckoutResponse = {
  orderId: number
  totalAmount: number
  couponCode: string | null
  discountAmount: number
  items: { productName: string; unitPrice: number; quantity: number; lineTotal: number }[]
  whatsappUrl: string | null
  whatsappMessage: string
}

function CartPage() {
  const cart = useCart()
  const queryComboId = Number(new URLSearchParams(window.location.search).get('comboId'))
  const comboCheckoutId = Number.isInteger(queryComboId) && queryComboId > 0 ? queryComboId : null
  const [comboCheckout, setComboCheckout] = useState<StorefrontCombo | null>(null)
  const [comboQuantity, setComboQuantity] = useState(1)
  const [comboSelections, setComboSelections] = useState<Record<string, number>>({})
  const [customerName, setCustomerName] = useState('')
  const [customerPhone, setCustomerPhone] = useState('')
  const [customerAddress, setCustomerAddress] = useState('')
  const [couponCode, setCouponCode] = useState('')
  const [isGiftWrap, setIsGiftWrap] = useState(false)
  const [giftMessage, setGiftMessage] = useState('')
  const [checkoutError, setCheckoutError] = useState<string | null>(null)
  const [confirmation, setConfirmation] = useState<CheckoutResponse | null>(null)
  const [submitting, setSubmitting] = useState(false)

  useEffect(() => {
    if (comboCheckoutId === null) return
    const controller = new AbortController()
    storefrontFetch(`/api/storefront/combos/${comboCheckoutId}`, { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error(response.status === 404 ? 'This combo is no longer available.' : `Combo request failed (${response.status}).`)
        return (await response.json()) as StorefrontCombo
      })
      .then(setComboCheckout)
      .catch((requestError: unknown) => {
        if (requestError instanceof DOMException && requestError.name === 'AbortError') return
        setCheckoutError(requestError instanceof Error ? requestError.message : 'The combo could not be loaded.')
      })
    return () => controller.abort()
  }, [comboCheckoutId])

  async function submitCheckout(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setCheckoutError(null)
    setSubmitting(true)

    try {
      const tokenResponse = await storefrontFetch('/api/auth/antiforgery', { credentials: 'include' })
      if (!tokenResponse.ok) throw new Error(`Could not prepare checkout (${tokenResponse.status}).`)
      const token = (await tokenResponse.json()) as { requestToken: string }

      const response = await storefrontFetch('/api/storefront/checkout', {
        method: 'POST',
        credentials: 'include',
        headers: {
          'Content-Type': 'application/json',
          'X-XSRF-TOKEN': token.requestToken,
        },
        body: JSON.stringify({
          customerName,
          customerPhone,
          customerAddress,
          items: comboCheckoutId === null ? cart.lines.map(line => ({
            productItemId: line.productItemId,
            quantity: line.quantity,
          })) : [],
          comboId: comboCheckoutId,
          comboQuantity,
          comboSelections,
          couponCode: couponCode.trim() || null,
          isGiftWrap,
          giftMessage: isGiftWrap ? giftMessage : null,
        }),
      })

      if (!response.ok) {
        let detail = `Checkout failed (${response.status}).`
        try {
          const problem = (await response.json()) as { detail?: string; title?: string }
          detail = problem.detail ?? problem.title ?? detail
        } catch {
          throw new Error(detail)
        }
        throw new Error(detail)
      }

      const order = (await response.json()) as CheckoutResponse
      setConfirmation(order)
      cart.clear()
    } catch (requestError) {
      setCheckoutError(requestError instanceof Error ? requestError.message : 'Checkout failed.')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="storefront">
      <header className="site-header detail-header">
        <a className="brand" href="/">
          <span className="brand-mark">S</span>
          <span>store_suite <small>STORE</small></span>
        </a>
        <a className="back-to-shop" href="/">← Continue shopping</a>
        <CartLink count={cart.count} />
      </header>
      <main>
        <div className="eyebrow">YOUR ORDER</div>
        <h1>{confirmation ? 'Order confirmed' : comboCheckoutId ? 'Combo checkout' : 'Shopping cart'}</h1>
        {cart.error && (
          <div className="notice error-notice" role="alert">
            <p>{cart.error}</p>
            <button className="text-button" type="button" onClick={() => cart.clear()}>Clear saved cart</button>
          </div>
        )}
        {checkoutError && <p className="status-message error" role="alert">{checkoutError}</p>}
        {confirmation ? (
          <section className="checkout-confirmation" aria-live="polite">
            <p>Order #{confirmation.orderId} has been placed.</p>
            <ul>
              {confirmation.items.map((item, index) => (
                <li key={`${item.productName}-${index}`}>{item.productName} × {item.quantity} — {currency.format(item.lineTotal)}</li>
              ))}
            </ul>
            {confirmation.discountAmount > 0 && <p>Coupon {confirmation.couponCode}: −{currency.format(confirmation.discountAmount)}</p>}
            <strong>Total: {currency.format(confirmation.totalAmount)}</strong>
            {confirmation.whatsappUrl
              ? <a className="apply-button whatsapp-link" href={confirmation.whatsappUrl} target="_blank" rel="noreferrer">Send order details on WhatsApp</a>
              : <details><summary>Copy order message</summary><pre>{confirmation.whatsappMessage}</pre></details>}
          </section>
        ) : comboCheckoutId !== null && !comboCheckout ? (
          <p className="status-message" role="status">Loading combo details…</p>
        ) : cart.lines.length === 0 && comboCheckoutId === null ? (
          <section className="empty-cart">
            <p>Your cart is empty.</p>
            <a className="apply-button continue-button" href="/">Browse the collection</a>
          </section>
        ) : (
          <div className="cart-layout">
            <section className="cart-lines" aria-label="Items in your cart">
              {comboCheckout && (
                <article className="combo-checkout-summary">
                  {comboCheckout.imageUrl && <img src={comboCheckout.imageUrl} alt="" />}
                  <div>
                    <h2>{comboCheckout.name}</h2>
                    <p>{currency.format(comboCheckout.comboPrice)} per bundle</p>
                    {comboCheckout.items.map((item) => (
                      <label className="combo-selection" key={item.id}>
                        {item.productName}
                        {item.alternatives.length > 0 ? (
                          <select
                            value={comboSelections[String(item.id)] ?? item.productItemId}
                            onChange={(event) => setComboSelections((current) => ({
                              ...current,
                              [String(item.id)]: Number(event.target.value),
                            }))}
                          >
                            <option value={item.productItemId}>{item.productName}</option>
                            {item.alternatives.map((alternative) => (
                              <option key={alternative.productItemId} value={alternative.productItemId}>
                                {alternative.productName} ({alternative.priceAdjustment >= 0 ? '+' : ''}{currency.format(alternative.priceAdjustment)})
                              </option>
                            ))}
                          </select>
                        ) : <span>× {item.quantity}</span>}
                      </label>
                    ))}
                    <label className="cart-quantity">
                      Bundles
                      <input type="number" min="1" value={comboQuantity} onChange={(event) => {
                        const next = Number(event.target.value)
                        if (Number.isInteger(next) && next > 0) setComboQuantity(next)
                      }} />
                    </label>
                  </div>
                </article>
              )}
              {comboCheckoutId === null && cart.lines.map((line) => (
                <article className="cart-line" key={line.productItemId}>
                  {line.imageUrl
                    ? <img src={line.imageUrl} alt="" />
                    : <span className="cart-image-placeholder">{line.name.slice(0, 1)}</span>}
                  <div className="cart-line-info">
                    <a href={`/products/${line.productItemId}`}>{line.name}</a>
                    <span>{currency.format(line.unitPrice)} each</span>
                    <strong>{currency.format(line.unitPrice * line.quantity)}</strong>
                  </div>
                  <label className="cart-quantity">
                    Qty
                    <input
                      type="number"
                      min="1"
                      max={line.quantityInStock}
                      value={line.quantity}
                      onChange={(event) => {
                        const next = Number(event.target.value)
                        if (Number.isInteger(next) && next > 0) {
                          const result = cart.setQuantity(line.productItemId, next)
                          if (result) setCheckoutError(result)
                          else setCheckoutError(null)
                        }
                      }}
                    />
                  </label>
                  <button className="text-button remove-cart-line" type="button" onClick={() => cart.remove(line.productItemId)}>Remove</button>
                </article>
              ))}
              {comboCheckoutId === null && <p className="cart-subtotal">Estimated subtotal <strong>{currency.format(cart.subtotal)}</strong></p>}
              <p className="muted">Final prices and stock are checked by the server when you place the order.</p>
            </section>

            <form className="checkout-form" onSubmit={submitCheckout}>
              <h2>Delivery details</h2>
              <label>Full name<input required value={customerName} onChange={(event) => setCustomerName(event.target.value)} /></label>
              <label>Phone number<input required type="tel" value={customerPhone} onChange={(event) => setCustomerPhone(event.target.value)} /></label>
              <label>Delivery address<textarea required rows={3} value={customerAddress} onChange={(event) => setCustomerAddress(event.target.value)} /></label>
              <label>Coupon code (optional)<input value={couponCode} onChange={(event) => setCouponCode(event.target.value)} /></label>
              <label className="gift-toggle"><input type="checkbox" checked={isGiftWrap} onChange={(event) => setIsGiftWrap(event.target.checked)} /> This is a gift</label>
              {isGiftWrap && <label>Gift message (optional)<textarea maxLength={300} rows={2} value={giftMessage} onChange={(event) => setGiftMessage(event.target.value)} /></label>}
              <button className="apply-button" type="submit" disabled={submitting || Boolean(cart.error)}>
                {submitting ? 'Placing order…' : 'Place order'}
              </button>
            </form>
          </div>
        )}
      </main>
      <footer className="site-footer"><span>store_suite</span><span>Made with care, chosen by you.</span></footer>
    </div>
  )
}

const productRoute = window.location.pathname.match(/^\/products\/(\d+)\/?$/)
const cartRoute = window.location.pathname === '/cart'
const wishlistRoute = window.location.pathname === '/wishlist'
const catalogRoute = window.location.pathname === '/catalog'
const offersRoute = window.location.pathname === '/offers'
const contactRoute = window.location.pathname === '/contact'
const aboutRoute = window.location.pathname === '/about'
const feedbackRoute = window.location.pathname === '/feedback'
const feedbackWallRoute = window.location.pathname === '/feedback/wall'
const comboRoute = window.location.pathname.match(/^\/combos\/(\d+)\/?$/)
const combosRoute = window.location.pathname === '/combos'
const urlParams = new URLSearchParams(window.location.search)
const hasCatalogFilterParams =
  urlParams.has('categoryId') ||
  urlParams.has('search') ||
  urlParams.has('minPrice') ||
  urlParams.has('maxPrice') ||
  urlParams.has('inStockOnly') ||
  urlParams.has('sortBy') ||
  urlParams.has('page')
const homeRoute = window.location.pathname === '/' && !hasCatalogFilterParams
const detailsReturnUrl = urlParams.get('returnUrl')

function App() {
  if (homeRoute) return <HomePage />
  if (cartRoute) return <CartPage />
  if (wishlistRoute) return <WishlistPage />
  if (offersRoute) return <OffersPage />
  if (contactRoute) return <ContactPage />
  if (aboutRoute) return <AboutPage />
  if (feedbackRoute) return <CustomerFeedbackPage />
  if (feedbackWallRoute) return <CustomerFeedbackPage wallOnly />
  if (comboRoute) return <CombosPage comboId={Number(comboRoute[1])} />
  if (combosRoute) return <CombosPage />
  if (productRoute) return <ProductDetailsPage productId={Number(productRoute[1])} />
  if (catalogRoute || window.location.pathname === '/') return <CatalogPage />
  return <CatalogPage />
}

export default App
