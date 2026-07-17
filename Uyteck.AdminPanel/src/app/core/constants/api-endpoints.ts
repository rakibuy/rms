// ============================================================
// api-endpoints.ts
// Central registry of all API endpoint paths.
// Usage: `${environment.apiBaseUrl}${API.AUTH.LOGIN}`
// ============================================================

export const API = {
    AUTH: {
        LOGIN:               '/auth/login',
        REGISTER:            '/auth/register',
        LOGOUT:              '/auth/logout',
        REFRESH_TOKEN:       '/auth/refresh-token',
        FORGOT_PASSWORD:     '/auth/forgot-password',
        RESET_PASSWORD:      '/auth/reset-password',
        CHANGE_PASSWORD:     '/auth/change-password',
        SEND_PASSWORD_OTP:   '/auth/send-password-otp',
        CHANGE_PASSWORD_OTP: '/auth/change-password-otp',
        CONFIRM_EMAIL:       '/auth/confirm-email',
        RESEND_CONFIRMATION: '/auth/resend-confirmation',
        GOOGLE_LOGIN:        '/auth/google-login'
    },
    USERS: {
        BASE:            '/user',
        BY_ID:           (id: number) => `/user/${id}`,
        PAGED:           '/user/paged',
        PERMISSIONS:     (id: number) => `/user/${id}/permissions`,
        ASSIGN_ROLES:    (id: number) => `/user/${id}/assign-roles`,
        MY_PROFILE:      '/user/me',
        UPDATE_PROFILE:  '/user/me',
        EXPORT:          '/user/export'
    },
    ROLES: {
        BASE:             '/role',
        BY_ID:            (id: number) => `/role/${id}`,
        HIERARCHY:        '/role/hierarchy',
        ASSIGN_PERMISSIONS: (id: number) => `/role/${id}/assign-permissions`
    },
    MENUS: {
        BASE:        '/menu',
        BY_ID:       (id: number) => `/menu/${id}`,
        HIERARCHY:   '/menu/hierarchy',
        USER_MENUS:  '/menu/user-menus'
    },
    MENU_CATEGORIES: {
        BASE:   '/menu-categories',
        BY_ID:  (id: number) => `/menu-categories/${id}`
    },
    ROLE_PERMISSIONS: {
        BASE:             '/rolemenu',
        BY_ID:            (id: number) => `/rolemenu/${id}`,
        BY_ROLE:          (roleId: number) => `/rolemenu/role/${roleId}`,
        BY_MENU:          (menuId: number) => `/rolemenu/menu/${menuId}`,
        GRID:             (roleId: number) => `/rolemenu/role/${roleId}/grid`,
        SAVE:             '/rolemenu/save',
        CHECK:            '/rolemenu/check'
    },
    DASHBOARD: {
        SUMMARY: '/dashboard/summary',
        BRANCH_COMPARISON: '/dashboard/branch-comparison'
    },
    AI: {
        CHAT:           '/ai/chat',
        SESSIONS:       '/ai/sessions',
        SESSION_BY_ID:  (id: number) => `/ai/sessions/${id}`,
        REBUILD:        '/ai/rebuild-vectors'
    },
    NOTIFICATIONS: {
        BASE:          '/notification',
        UNREAD_COUNT:  '/notification/unread-count',
        MARK_READ:     (id: number) => `/notification/${id}/read`,
        MARK_ALL_READ: '/notification/read-all',
        DELETE:        (id: number) => `/notification/${id}`,
        BROADCAST:     '/notification/broadcast'
    },
    AUDIT_LOG: {
        LIST: '/auditlog/list'
    },
    APP_SETTINGS: {
        LIST:       '/appsetting/list',
        CATEGORIES: '/appsetting/categories',
        BY_ID:      (id: number) => `/appsetting/${id}`,
        UPSERT:     '/appsetting',
        DELETE:     (id: number) => `/appsetting/${id}`
    },
    BRANCHES: {
        BASE:   '/branch',
        BY_ID:  (id: number) => `/branch/${id}`,
        PAGED:  '/branch/paged'
    },
    MENU_ITEM_CATEGORIES: {
        BASE:   '/menu-item-categories',
        BY_ID:  (id: number) => `/menu-item-categories/${id}`,
        PAGED:  '/menu-item-categories/paged'
    },
    MENU_ITEMS: {
        BASE:   '/menu-items',
        BY_ID:  (id: number) => `/menu-items/${id}`,
        PAGED:  '/menu-items/paged'
    },
    ADDONS: {
        BASE:   '/addon',
        BY_ID:  (id: number) => `/addon/${id}`,
        PAGED:  '/addon/paged'
    },
    TABLES: {
        BASE:   '/tables',
        BY_ID:  (id: number) => `/tables/${id}`,
        PAGED:  '/tables/paged',
        MERGE:  (id: number) => `/tables/${id}/merge`,
        SPLIT:  (id: number) => `/tables/${id}/split`,
        TRANSFER: (id: number) => `/tables/${id}/transfer`
    },
    RESERVATIONS: {
        BASE:   '/reservations',
        BY_ID:  (id: number) => `/reservations/${id}`,
        PAGED:  '/reservations/paged',
        STATUS: (id: number) => `/reservations/${id}/status`
    },
    ORDERS: {
        BASE:              '/orders',
        BY_ID:             (id: number) => `/orders/${id}`,
        PAGED:              '/orders/paged',
        SEND_TO_KITCHEN:   (id: number) => `/orders/${id}/send-to-kitchen`,
        STATUS:            (id: number) => `/orders/${id}/status`,
        ITEM_KITCHEN_STATUS: (id: number, itemId: number) => `/orders/${id}/items/${itemId}/kitchen-status`,
        CHECKOUT:          (id: number) => `/orders/${id}/checkout`,
        SPLIT:             (id: number) => `/orders/${id}/split`,
        MERGE:             (id: number) => `/orders/${id}/merge`,
        KITCHEN_QUEUE:     (branchId: number) => `/orders/kitchen-queue/${branchId}`,
        RECEIPT:           (id: number) => `/orders/${id}/receipt`,
        SEND_RECEIPT:      (id: number) => `/orders/${id}/send-receipt`
    },
    CUSTOMERS: {
        BASE:           '/customers',
        BY_ID:          (id: number) => `/customers/${id}`,
        PAGED:          '/customers/paged',
        SEARCH:         '/customers/search',
        ORDER_HISTORY:  (id: number) => `/customers/${id}/order-history`,
        FAVORITE_ITEMS: (id: number) => `/customers/${id}/favorite-items`,
        WALLET_TOP_UP:  (id: number) => `/customers/${id}/wallet/top-up`,
        REDEEM_POINTS:  (id: number) => `/customers/${id}/loyalty/redeem-points`
    },
    MEMBERSHIP_LEVELS: {
        BASE:   '/membership-levels',
        BY_ID:  (id: number) => `/membership-levels/${id}`
    },
    COUPONS: {
        BASE:     '/coupons',
        BY_ID:    (id: number) => `/coupons/${id}`,
        PAGED:    '/coupons/paged',
        VALIDATE: '/coupons/validate'
    },
    RAW_MATERIALS: {
        BASE:         '/raw-materials',
        BY_ID:        (id: number) => `/raw-materials/${id}`,
        PAGED:        '/raw-materials/paged',
        LOW_STOCK:    '/raw-materials/low-stock',
        EXPIRING:     '/raw-materials/expiring',
        ADJUST_STOCK: (id: number) => `/raw-materials/${id}/adjust-stock`
    },
    SUPPLIERS: {
        BASE:             '/suppliers',
        BY_ID:            (id: number) => `/suppliers/${id}`,
        PAGED:            '/suppliers/paged',
        DUE:              (id: number) => `/suppliers/${id}/due`,
        PURCHASE_HISTORY: (id: number) => `/suppliers/${id}/purchase-history`
    },
    PURCHASE_ORDERS: {
        BASE:          '/purchase-orders',
        BY_ID:         (id: number) => `/purchase-orders/${id}`,
        PAGED:         '/purchase-orders/paged',
        SUBMIT:        (id: number) => `/purchase-orders/${id}/submit`,
        RECEIVE_GOODS: (id: number) => `/purchase-orders/${id}/receive-goods`,
        PAYMENTS:      (id: number) => `/purchase-orders/${id}/payments`,
        CANCEL:        (id: number) => `/purchase-orders/${id}`
    },
    PURCHASE_RETURNS: {
        BASE:               '/purchase-returns',
        BY_ID:              (id: number) => `/purchase-returns/${id}`,
        BY_PURCHASE_ORDER:  (purchaseOrderId: number) => `/purchase-returns/by-purchase-order/${purchaseOrderId}`
    },
    RECIPES: {
        BASE:          '/recipes',
        BY_ID:         (id: number) => `/recipes/${id}`,
        PAGED:         '/recipes/paged',
        BY_MENU_ITEM:  (menuItemId: number) => `/recipes/by-menu-item/${menuItemId}`,
        FOOD_COST:     (menuItemId: number) => `/recipes/food-cost/${menuItemId}`
    },
    DELIVERY_STAFF: {
        BASE:      '/delivery-persons',
        BY_ID:     (id: number) => `/delivery-persons/${id}`,
        PAGED:     '/delivery-persons/paged',
        AVAILABLE: (branchId: number) => `/delivery-persons/available?branchId=${branchId}`
    },
    DELIVERIES: {
        BASE:       '/deliveries',
        BY_ID:      (id: number) => `/deliveries/${id}`,
        PAGED:      '/deliveries/paged',
        ASSIGN:     (id: number) => `/deliveries/${id}/assign`,
        PICKUP:     (id: number) => `/deliveries/${id}/pickup`,
        ON_THE_WAY: (id: number) => `/deliveries/${id}/on-the-way`,
        LOCATION:   (id: number) => `/deliveries/${id}/location`,
        DELIVER:    (id: number) => `/deliveries/${id}/deliver`,
        FAIL:       (id: number) => `/deliveries/${id}/fail`
    },
    EMPLOYEES: {
        BASE:   '/employee-profiles',
        BY_ID:  (id: number) => `/employee-profiles/${id}`,
        PAGED:  '/employee-profiles/paged'
    },
    SHIFTS: {
        BASE:              '/shifts',
        BY_ID:             (id: number) => `/shifts/${id}`,
        ASSIGNMENTS:       '/shifts/assignments',
        ASSIGNMENT_BY_ID:  (id: number) => `/shifts/assignments/${id}`
    },
    ATTENDANCE: {
        CHECK_IN:  (employeeProfileId: number) => `/attendance/check-in/${employeeProfileId}`,
        CHECK_OUT: (employeeProfileId: number) => `/attendance/check-out/${employeeProfileId}`,
        BY_EMPLOYEE: (employeeProfileId: number) => `/attendance/employee/${employeeProfileId}`,
        PAGED:     '/attendance/paged',
        MANUAL:    '/attendance/manual'
    },
    LEAVE_REQUESTS: {
        BASE:    '/leave-requests',
        BY_ID:   (id: number) => `/leave-requests/${id}`,
        PAGED:   '/leave-requests/paged',
        APPROVE: (id: number) => `/leave-requests/${id}/approve`,
        REJECT:  (id: number) => `/leave-requests/${id}/reject`
    },
    PAYROLL: {
        BASE:      '/payroll',
        BY_ID:     (id: number) => `/payroll/${id}`,
        PAGED:     '/payroll/paged',
        GENERATE:  '/payroll/generate',
        APPROVE:   (id: number) => `/payroll/${id}/approve`,
        MARK_PAID: (id: number) => `/payroll/${id}/mark-paid`,
        ADJUST:    (id: number) => `/payroll/${id}/adjust`
    },
    EXPENSE_CATEGORIES: {
        BASE:  '/expense-categories',
        BY_ID: (id: number) => `/expense-categories/${id}`
    },
    EXPENSES: {
        BASE:    '/expenses',
        BY_ID:   (id: number) => `/expenses/${id}`,
        PAGED:   '/expenses/paged',
        APPROVE: (id: number) => `/expenses/${id}/approve`,
        REJECT:  (id: number) => `/expenses/${id}/reject`
    },
    TAX_RULES: {
        BASE:    '/tax-rules',
        BY_ID:   (id: number) => `/tax-rules/${id}`,
        COMPUTE: '/tax-rules/compute'
    },
    ACCOUNTING_REPORTS: {
        INCOME_SUMMARY:         '/accounting-reports/income-summary',
        CASH_BOOK:              '/accounting-reports/cash-book',
        BANK_BOOK:              '/accounting-reports/bank-book',
        PROFIT_AND_LOSS:        '/accounting-reports/profit-and-loss',
        BALANCE_SHEET_SNAPSHOT: '/accounting-reports/balance-sheet-snapshot'
    },
    JOURNAL_ENTRIES: {
        BASE:          '/journal-entries',
        BY_ID:         (id: number) => `/journal-entries/${id}`,
        PAGED:         '/journal-entries/paged',
        TRIAL_BALANCE: '/journal-entries/trial-balance'
    },
    REPORTS: {
        SALES:      '/reports/sales',
        INVENTORY:  '/reports/inventory',
        CUSTOMERS:  '/reports/customers',
        EMPLOYEES:  '/reports/employees',
        VAT_TAX:    '/reports/vat-tax',
        PURCHASES:  '/reports/purchases',
        KITCHEN:    '/reports/kitchen',
        DELIVERY:   '/reports/delivery'
    },
    // Public / unauthenticated endpoints — QR "Scan & Order" digital menu. No JWT is attached to these calls.
    PUBLIC: {
        MENU:          (branchId: number) => `/public/menu/${branchId}`,
        TABLE_INFO:    (tableId: number) => `/public/menu/table/${tableId}`,
        QR_TABLE:      (tableId: number) => `/public/qr/table/${tableId}`,
        PLACE_ORDER:   '/public/orders',
        ORDER_STATUS:  (id: number) => `/public/orders/${id}/status`,
        QR_PAYMENT:    (orderId: number) => `/public/qr/payment/${orderId}`,
        INITIATE_PAYMENT: (orderId: number) => `/public/orders/${orderId}/pay`
    },
    STOCK_TRANSFERS: {
        BASE:    '/stock-transfers',
        BY_ID:   (id: number) => `/stock-transfers/${id}`,
        PAGED:   '/stock-transfers/paged',
        APPROVE: (id: number) => `/stock-transfers/${id}/approve`,
        SHIP:    (id: number) => `/stock-transfers/${id}/ship`,
        RECEIVE: (id: number) => `/stock-transfers/${id}/receive`,
        CANCEL:  (id: number) => `/stock-transfers/${id}`
    },
    PRINTERS: {
        BASE:        '/printers',
        BY_ID:       (id: number) => `/printers/${id}`,
        PAGED:       '/printers/paged',
        SET_DEFAULT: (id: number) => `/printers/${id}/set-default`
    },
    PRINT_JOBS: {
        PAGED: '/print-jobs/paged'
    },
    IP_RESTRICTIONS: {
        BASE:  '/ip-restriction-rules',
        BY_ID: (id: number) => `/ip-restriction-rules/${id}`,
        PAGED: '/ip-restriction-rules/paged'
    },
    SYSTEM_BACKUP: {
        CREATE:   '/system/backup',
        LIST:     '/system/backup',
        DOWNLOAD: (fileName: string) => `/system/backup/${fileName}/download`,
        RESTORE:  '/system/backup/restore'
    }
} as const;
