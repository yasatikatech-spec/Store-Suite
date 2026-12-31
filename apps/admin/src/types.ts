export type AdminSession = {
  username: string
  roles: string[]
  modules: string[]
  storeName?: string | null
  logoUrl?: string | null
  gstEnabled?: boolean
  gstin?: string | null
}

export function isStaffOnly(session: AdminSession): boolean {
  return session.roles.includes('Staff') && !session.roles.includes('Admin') && !session.roles.includes('Manager')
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

export type DashboardRecentTransaction = {
  type: 'Sale' | 'Purchase' | string
  reference: string
  party: string
  date: string
  amount: number
  status: string
  href: string
}

export type DashboardProductInsight = {
  name: string
  quantitySold: number
  revenue: number
  stockRemaining: number
}

export type DashboardPaymentSplit = {
  method: string
  amount: number
  count: number
  percentage: number
}

export type DashboardPeriodComparison = {
  periodLabel: string
  previousPeriodLabel: string
  salesTotal: number
  previousSalesTotal: number
  salesCount: number
  previousSalesCount: number
  grossProfit: number
  previousGrossProfit: number
  expensesTotal: number
  previousExpensesTotal: number
  netProfit: number
  previousNetProfit: number
}

export type Dashboard = {
  storeUrl: string | null
  todaySalesTotal: number
  todaySalesCount: number
  todayNetSales: number
  todayCostOfGoodsSold: number
  todayGrossProfit: number
  monthSalesTotal: number
  monthSalesCount: number
  monthNetSales: number
  monthCostOfGoodsSold: number
  monthGrossProfit: number
  monthExpensesTotal: number
  monthNetProfit: number
  receivablesTotal: number
  receivablesOverdue: number
  payablesTotal: number
  payablesOverdue: number
  pendingOrdersCount: number
  pendingOrdersValue: number
  lowStockCount: number
  totalProducts: number
  stockValue: number
  walletBalance: number
  walletPendingCredit: number
  walletCashBalance: number
  periodComparison: DashboardPeriodComparison
  salesMonthlyTrend: DashboardMonth[]
  purchasesMonthlyTrend: DashboardMonth[]
  categoryDistribution: DashboardCategory[]
  categorySales: DashboardCategorySales[]
  recentTransactions: DashboardRecentTransaction[]
  topSellingProducts: DashboardProductInsight[]
  slowMovingProducts: DashboardProductInsight[]
  paymentSplit: DashboardPaymentSplit[]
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
  dataType: 'Text' | 'Number' | 'Date' | 'Dropdown'
  isRequired: boolean
  isVariant?: boolean
  displayOrder: number
  defaultValue: string | null
}

export type AdminProductType = {
  id: number
  name: string
  unit?: string
  tracksStock?: boolean
  allowsDecimalQuantity?: boolean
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
