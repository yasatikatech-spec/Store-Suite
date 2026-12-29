export type AdminSession = {
  username: string
  roles: string[]
  modules: string[]
}

export type DashboardMonth = {
  label: string
  value: number
}

export type DashboardCategory = {
  name: string
  quantity: number
  percentage: number
}

export type DashboardCategorySales = {
  name: string
  quantitySold: number
}

export type Dashboard = {
  storeUrl: string | null
  todaySalesTotal: number
  todaySalesCount: number
  monthSalesTotal: number
  monthSalesCount: number
  pendingOrdersCount: number
  pendingOrdersValue: number
  lowStockCount: number
  totalProducts: number
  stockValue: number
  walletBalance: number
  walletPendingCredit: number
  walletCashBalance: number
  salesMonthlyTrend: DashboardMonth[]
  purchasesMonthlyTrend: DashboardMonth[]
  categoryDistribution: DashboardCategory[]
  categorySales: DashboardCategorySales[]
}

export type AdminCategory = {
  id: number
  name: string
  description: string | null
  imageUrl: string | null
  productTypeId: number
  productTypeName: string
  isActive: boolean
  productItemCount: number
  parentCategoryId: number | null
  parentCategoryName: string | null
  subcategoryCount: number
  subcategories: AdminCategory[]
}

export type AdminCategoryList = {
  items: AdminCategory[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type AdminCategoryLookups = {
  productTypes: { id: number; name: string; productTypeId?: number }[]
  parentCategories: { id: number; name: string; productTypeId?: number }[]
}

export type AdminReview = {
  id: number
  productItemId: number
  productName: string
  customerName: string
  rating: number
  comment: string
  isApproved: boolean
  isFeatured: boolean
  createdAt: string
}

export type AdminReviewPage = {
  items: AdminReview[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type AdminFeedbackPhoto = {
  id: number
  imageUrl: string
  customerName: string | null
  rating: number | null
  isFeatured: boolean
  createdAt: string
}

export type AdminStockAlertGroup = {
  productItemId: number
  productName: string
  requests: { id: number; contactValue: string; createdAt: string }[]
}

export type AdminProductTypeAttribute = {
  id: number
  name: string
  dataType: 'Text' | 'Number'
  isRequired: boolean
  displayOrder: number
  defaultValue: string | null
}

export type AdminProductType = {
  id: number
  name: string
  isActive: boolean
  categoryCount: number
  productItemCount: number
  attributes: AdminProductTypeAttribute[]
}

export type ScreenProps = {
  csrfToken: string | null
  session: AdminSession
  onSignOut: () => void
  onNavigate: (path: string) => void
}
