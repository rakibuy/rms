using Uyteck.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Uyteck.Infrastructure.Data;

/// <summary>
/// Seeds the database on first run (idempotent — safe to call every startup).
///
/// Roles created:
///   SuperAdmin  → ALL permissions on every menu
///   Admin       → CREATE, READ, UPDATE, DELETE on every menu
///   User        → READ only on every menu  (default role for new users)
///
/// User created:
///   admin / Admin@123  → SuperAdmin role
/// </summary>
public static class DatabaseSeeder
{
    // ── Permission sets per role ─────────────────────────────────────────────
    private static readonly string[] SuperAdminPermissions =
    [
        "CREATE", "READ", "UPDATE", "DELETE",
        "APPROVE", "EXPORT", "IMPORT", "PRINT",
        "SHARE", "PUBLISH", "ARCHIVE", "RESTORE",
        "VIEW_REPORTS", "DOWNLOAD", "ASSIGN"
    ];

    private static readonly string[] AdminPermissions =
    [
        "CREATE", "READ", "UPDATE", "DELETE",
        "EXPORT", "IMPORT", "PRINT", "VIEW_REPORTS", "DOWNLOAD"
    ];

    private static readonly string[] UserPermissions =
    [
        "READ"
    ];

    // ════════════════════════════════════════════════════════════════════════
    // ENTRY POINT
    // ════════════════════════════════════════════════════════════════════════

    public static async Task SeedAsync(ApplicationDbContext db, ILogger logger)
    {
        logger.LogInformation("Starting database seed...");

        // ── 1. Menu Categories ────────────────────────────────────────────────
        var categories = await SeedMenuCategoriesAsync(db, logger);

        // ── 2. Menus ─────────────────────────────────────────────────────────
        var menus = await SeedMenusAsync(db, logger, categories);

        // ── 2b. One-time menu migrations (idempotent) ─────────────────────────
        await MigrateMenusAsync(db, logger);

        // ── 3. Roles ─────────────────────────────────────────────────────────
        var superAdminRole = await SeedRoleAsync(db, logger, "SuperAdmin", "Full system access — all permissions",       hierarchyLevel: 0);
        var adminRole      = await SeedRoleAsync(db, logger, "Admin",      "Administrative access — CRUD on all menus", hierarchyLevel: 5);
        var userRole       = await SeedRoleAsync(db, logger, "User",       "Default role for regular users — read-only", hierarchyLevel: 10);

        // ── 3b. Restaurant-specific roles (no default permissions — assigned later via Role-Menu-Permission UI) ──
        await SeedRoleAsync(db, logger, "Owner",             "Restaurant owner",                     hierarchyLevel: 1);
        await SeedRoleAsync(db, logger, "Manager",           "Branch/restaurant manager",             hierarchyLevel: 5);
        await SeedRoleAsync(db, logger, "Cashier",           "Handles billing and payments",          hierarchyLevel: 10);
        await SeedRoleAsync(db, logger, "Waiter",            "Takes and serves orders",                hierarchyLevel: 10);
        await SeedRoleAsync(db, logger, "Chef",               "Prepares food orders",                   hierarchyLevel: 10);
        await SeedRoleAsync(db, logger, "Kitchen Staff",     "Assists kitchen operations",             hierarchyLevel: 10);
        await SeedRoleAsync(db, logger, "Delivery Man",      "Handles delivery orders",                hierarchyLevel: 10);
        await SeedRoleAsync(db, logger, "Accountant",        "Manages accounts and finances",          hierarchyLevel: 10);
        await SeedRoleAsync(db, logger, "Inventory Manager", "Manages stock and inventory",            hierarchyLevel: 10);

        // ── 4. Permissions ───────────────────────────────────────────────────
        await SeedRolePermissionsAsync(db, logger, superAdminRole, menus, SuperAdminPermissions);
        await SeedRolePermissionsAsync(db, logger, adminRole,      menus, AdminPermissions);
        await SeedRolePermissionsAsync(db, logger, userRole,       menus, UserPermissions);

        // ── 5. System users ──────────────────────────────────────────────────
        await SeedSuperAdminUserAsync(db, logger, superAdminRole);
        await SeedDefaultUserAsync(db, logger, userRole);

        // ── 6. Restaurant profile default settings (reuses AppSetting infra) ──
        await SeedRestaurantProfileSettingsAsync(db, logger);

        // ── 7. Membership levels + loyalty default settings ────────────────────
        await SeedMembershipLevelsAsync(db, logger);
        await SeedLoyaltySettingsAsync(db, logger);

        // ── 8. Delivery default settings ────────────────────────────────────
        await SeedDeliverySettingsAsync(db, logger);

        // ── 9. Payroll default settings ──────────────────────────────────────
        await SeedPayrollSettingsAsync(db, logger);

        // ── 10. Accounting: default expense categories + default tax rule ─────
        await SeedExpenseCategoriesAsync(db, logger);
        await SeedDefaultTaxRuleAsync(db, logger);

        // ── 11. Security & Integrations: Google Analytics tracking id (Phase 13) ──
        await SeedIntegrationSettingsAsync(db, logger);

        logger.LogInformation("Database seed completed.");
    }

    // ════════════════════════════════════════════════════════════════════════
    // INTEGRATIONS  (default AppSetting rows under Category = "Integrations")
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedIntegrationSettingsAsync(ApplicationDbContext db, ILogger logger)
    {
        const string category = "Integrations";

        var defs = new[]
        {
            // Mirrors appsettings.json's GoogleAnalytics:TrackingId — empty by default (Angular only
            // injects the GA script when this is set to a real "G-XXXXXXX" id).
            new { Key = "GoogleAnalytics:TrackingId", Value = "", Description = "Google Analytics 4 Measurement ID (e.g. G-XXXXXXXXXX). Leave blank to disable GA." },
        };

        var existingKeys = await db.AppSettings
            .IgnoreQueryFilters()
            .Where(s => s.Category == category)
            .Select(s => s.SettingKey)
            .ToListAsync();

        var existingSet = existingKeys.ToHashSet();
        int added = 0;

        foreach (var def in defs)
        {
            if (existingSet.Contains(def.Key)) continue;

            db.AppSettings.Add(new AppSetting
            {
                SettingKey   = def.Key,
                SettingValue = def.Value,
                Description  = def.Description,
                Category     = category,
                IsEncrypted  = false,
                IsReadonly   = false,
                IsDeleted    = false,
                CreatedAt    = DateTime.UtcNow,
                UpdatedAt    = DateTime.UtcNow
            });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} integration settings.", added);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // ONE-TIME MENU MIGRATIONS  (idempotent — safe to run every startup)
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Handles structural menu moves that cannot be expressed in the normal
    /// idempotent seed (which matches by Title + ParentMenuId).
    ///
    /// Each migration is a no-op once the row already reflects the target state.
    /// </summary>
    private static async Task MigrateMenusAsync(ApplicationDbContext db, ILogger logger)
    {
        // ── Move "Role Assignment" from User Management → Administration ──────
        // Find the "User Management" and "Administration" parent menus
        var umParent = await db.Menus.IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.Title == "User Management" && m.ParentMenuId == null);

        var adminParent = await db.Menus.IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.Title == "Administration" && m.ParentMenuId == null);

        if (umParent != null && adminParent != null)
        {
            // Find the old row: "Role Assignment" under User Management
            var oldRow = await db.Menus.IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Title == "Role Assignment" && m.ParentMenuId == umParent.Id);

            if (oldRow != null)
            {
                oldRow.ParentMenuId  = adminParent.Id;
                oldRow.CategoryId    = adminParent.CategoryId;
                oldRow.Url           = "/administration/role-assignment";
                oldRow.DisplayOrder  = 3;
                oldRow.IsSystem      = true;
                oldRow.UpdatedAt     = DateTime.UtcNow;
                await db.SaveChangesAsync();
                logger.LogInformation("Migrated 'Role Assignment' menu from User Management → Administration.");
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // MENU CATEGORIES
    // ════════════════════════════════════════════════════════════════════════

    private static async Task<Dictionary<string, MenuCategory>> SeedMenuCategoriesAsync(
        ApplicationDbContext db, ILogger logger)
    {
        var categoryDefs = new[]
        {
            new { Name = "Dashboard",      Icon = "pi pi-home",          Description = "Main dashboard and overview",                   Order = 1 },
            new { Name = "User Management",Icon = "pi pi-users",         Description = "User accounts and role assignments",            Order = 2 },
            new { Name = "Administration", Icon = "pi pi-shield",        Description = "System administration — roles, settings, audit",Order = 3 },
            new { Name = "Reports",        Icon = "pi pi-chart-bar",     Description = "Reports and analytics",                        Order = 4 },
            new { Name = "Analytics",      Icon = "pi pi-chart-line",    Description = "Data analytics and insights",                  Order = 5 },
            new { Name = "Notifications",  Icon = "pi pi-bell",          Description = "Notifications and alerts",                     Order = 6 },
            new { Name = "AI Tools",       Icon = "pi pi-sparkles",      Description = "AI-powered features and assistants",           Order = 7 },
            new { Name = "Restaurant Setup", Icon = "pi pi-building",    Description = "Branches and restaurant profile configuration", Order = 8 },
            new { Name = "Menu Catalog",   Icon = "pi pi-book",         Description = "Menu categories, items, variants and add-ons",  Order = 9 },
            new { Name = "Tables & Reservations", Icon = "pi pi-calendar", Description = "Table management and customer reservations", Order = 10 },
            new { Name = "Point of Sale", Icon = "pi pi-shopping-cart", Description = "POS checkout, kitchen display and order management", Order = 11 },
            new { Name = "Customers & Loyalty", Icon = "pi pi-heart", Description = "Customers, membership tiers, coupons and loyalty",  Order = 12 },
            new { Name = "Inventory & Purchasing", Icon = "pi pi-box", Description = "Raw materials, suppliers, purchase orders and recipes", Order = 13 },
            new { Name = "Delivery Management", Icon = "pi pi-truck", Description = "Delivery staff, assignment and live delivery tracking", Order = 14 },
            new { Name = "Employee HR", Icon = "pi pi-id-card", Description = "Employee profiles, shifts, attendance, leave and payroll", Order = 15 },
            new { Name = "Accounting & Expenses", Icon = "pi pi-calculator", Description = "Expense categories, expenses, tax rules, accounting reports and journal entries", Order = 16 },
            new { Name = "Multi-Branch & Printers", Icon = "pi pi-print", Description = "Inter-branch stock transfers and printer/print-job configuration", Order = 17 },
            new { Name = "Security & Integrations", Icon = "pi pi-shield", Description = "IP restrictions, database backup/restore and payment gateway settings", Order = 18 },
        };

        var result = new Dictionary<string, MenuCategory>();

        foreach (var def in categoryDefs)
        {
            var existing = await db.MenuCategories
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Name == def.Name);

            if (existing == null)
            {
                existing = new MenuCategory
                {
                    Name         = def.Name,
                    Icon         = def.Icon,
                    Description  = def.Description,
                    DisplayOrder = def.Order,
                    IsActive     = true,
                    IsDeleted    = false,
                    CreatedAt    = DateTime.UtcNow,
                    UpdatedAt    = DateTime.UtcNow
                };
                db.MenuCategories.Add(existing);
                logger.LogInformation("Seeding menu category: {Name}", def.Name);
            }

            result[def.Name] = existing;
        }

        await db.SaveChangesAsync();
        return result;
    }

    // ════════════════════════════════════════════════════════════════════════
    // MENUS
    // ════════════════════════════════════════════════════════════════════════

    private static async Task<List<Menu>> SeedMenusAsync(
        ApplicationDbContext db, ILogger logger,
        Dictionary<string, MenuCategory> categories)
    {
        // Parent menus — NOTE: icons use PrimeNG "pi pi-*" format
        var parentDefs = new[]
        {
            new { Title = "Dashboard",       Url = "/",             Icon = "pi pi-home",        Category = "Dashboard",       Order = 1 },
            new { Title = "User Management", Url = "/users",        Icon = "pi pi-users",       Category = "User Management", Order = 2 },
            new { Title = "Administration",  Url = "/roles",        Icon = "pi pi-shield",      Category = "Administration",  Order = 3 },
            new { Title = "AI Assistant",    Url = "/ai",           Icon = "pi pi-sparkles",    Category = "AI Tools",        Order = 4 },
            new { Title = "Restaurant Setup", Url = "/branches",    Icon = "pi pi-building",    Category = "Restaurant Setup", Order = 5 },
            new { Title = "Menu Catalog",     Url = "/menu-categories", Icon = "pi pi-book",     Category = "Menu Catalog",     Order = 6 },
            new { Title = "Tables & Reservations", Url = "/tables",   Icon = "pi pi-calendar",  Category = "Tables & Reservations", Order = 7 },
            new { Title = "Point of Sale",   Url = "/pos",          Icon = "pi pi-shopping-cart", Category = "Point of Sale", Order = 8 },
            new { Title = "Customers & Loyalty", Url = "/customers", Icon = "pi pi-heart",       Category = "Customers & Loyalty", Order = 9 },
            new { Title = "Inventory & Purchasing", Url = "/raw-materials", Icon = "pi pi-box",  Category = "Inventory & Purchasing", Order = 10 },
            new { Title = "Delivery Management", Url = "/delivery-staff", Icon = "pi pi-truck",  Category = "Delivery Management", Order = 11 },
            new { Title = "Employee HR",         Url = "/employees",     Icon = "pi pi-id-card", Category = "Employee HR",       Order = 12 },
            new { Title = "Accounting & Expenses", Url = "/expense-categories", Icon = "pi pi-calculator", Category = "Accounting & Expenses", Order = 13 },
            new { Title = "Reports",              Url = "/reports/sales",       Icon = "pi pi-chart-bar",  Category = "Reports",              Order = 14 },
            new { Title = "Multi-Branch & Printers", Url = "/stock-transfers", Icon = "pi pi-print", Category = "Multi-Branch & Printers", Order = 15 },
            new { Title = "Security & Integrations", Url = "/ip-restrictions", Icon = "pi pi-shield", Category = "Security & Integrations", Order = 16 },
        };

        var parentMenus = new Dictionary<string, Menu>();

        foreach (var def in parentDefs)
        {
            var existing = await db.Menus
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Title == def.Title && m.ParentMenuId == null);

            var categoryId = categories.TryGetValue(def.Category, out var cat) ? cat.Id : (int?)null;

            if (existing == null)
            {
                existing = new Menu
                {
                    Title        = def.Title,
                    Url          = def.Url,
                    Icon         = def.Icon,
                    MenuType     = "PARENT",
                    Level        = 1,
                    DisplayOrder = def.Order,
                    CategoryId   = categoryId,
                    IsActive     = true,
                    IsDeleted    = false,
                    IsSystem     = true,
                    CreatedAt    = DateTime.UtcNow,
                    UpdatedAt    = DateTime.UtcNow
                };
                db.Menus.Add(existing);
                logger.LogInformation("Seeding parent menu: {Title}", def.Title);
            }
            else
            {
                // Ensure IsSystem and other fields are up-to-date on existing records
                existing.Icon       = def.Icon;
                existing.CategoryId = categoryId;
                existing.IsSystem   = true;
                existing.UpdatedAt  = DateTime.UtcNow;
            }

            parentMenus[def.Title] = existing;
        }

        await db.SaveChangesAsync();

        // Child menus — NOTE: icons use PrimeNG "pi pi-*" format
        var childDefs = new[]
        {
            // ── Dashboard ──────────────────────────────────────────────────────
            new { Parent = "Dashboard",      Title = "Overview",            Url = "/",                        Icon = "pi pi-home",              Order = 1 },

            // ── User Management ───────────────────────────────────────────────
            new { Parent = "User Management",Title = "Users",               Url = "/users",                              Icon = "pi pi-user",              Order = 1 },

            // ── Administration ─────────────────────────────────────────────────
            // Roles & Permissions
            new { Parent = "Administration", Title = "Roles",               Url = "/roles",                              Icon = "pi pi-id-card",           Order = 1 },
            new { Parent = "Administration", Title = "Role Permissions",    Url = "/permissions",                        Icon = "pi pi-lock",              Order = 2 },
            // Role Assignment (moved from User Management — MigrateMenusAsync handles existing rows)
            new { Parent = "Administration", Title = "Role Assignment",     Url = "/administration/role-assignment",     Icon = "pi pi-user-plus",         Order = 3 },
            // Menus
            new { Parent = "Administration", Title = "Menus",               Url = "/menus",                              Icon = "pi pi-bars",              Order = 4 },
            new { Parent = "Administration", Title = "Menu Categories",     Url = "/menus/categories",                   Icon = "pi pi-tag",               Order = 5 },
            // System
            new { Parent = "Administration", Title = "App Settings",        Url = "/administration/settings",            Icon = "pi pi-sliders-h",         Order = 6 },
            new { Parent = "Administration", Title = "Audit Log",           Url = "/administration/audit-log",           Icon = "pi pi-history",           Order = 7 },

            // ── AI Assistant ───────────────────────────────────────────────────
            new { Parent = "AI Assistant",   Title = "Knowledge Assistant", Url = "/ai",                      Icon = "pi pi-comment",           Order = 1 },

            // ── Restaurant Setup ──────────────────────────────────────────────
            new { Parent = "Restaurant Setup", Title = "Branches",            Url = "/branches",             Icon = "pi pi-map-marker",        Order = 1 },
            new { Parent = "Restaurant Setup", Title = "Restaurant Profile",  Url = "/restaurant-profile",   Icon = "pi pi-building",          Order = 2 },

            // ── Menu Catalog ──────────────────────────────────────────────────
            new { Parent = "Menu Catalog",    Title = "Categories",           Url = "/menu-categories",      Icon = "pi pi-tags",               Order = 1 },
            new { Parent = "Menu Catalog",    Title = "Menu Items",           Url = "/menu-items",           Icon = "pi pi-list",               Order = 2 },
            new { Parent = "Menu Catalog",    Title = "Add-ons",              Url = "/addons",                Icon = "pi pi-plus-circle",        Order = 3 },

            // ── Tables & Reservations ────────────────────────────────────────
            new { Parent = "Tables & Reservations", Title = "Tables",         Url = "/tables",                Icon = "pi pi-table",              Order = 1 },
            new { Parent = "Tables & Reservations", Title = "Reservations",   Url = "/reservations",          Icon = "pi pi-calendar-clock",     Order = 2 },

            // ── Point of Sale ────────────────────────────────────────────────
            new { Parent = "Point of Sale",   Title = "POS",              Url = "/pos",                   Icon = "pi pi-shopping-cart",      Order = 1 },
            new { Parent = "Point of Sale",   Title = "Kitchen Display",  Url = "/kds",                   Icon = "pi pi-clock",              Order = 2 },
            new { Parent = "Point of Sale",   Title = "Orders",           Url = "/orders",                Icon = "pi pi-receipt",            Order = 3 },

            // ── Customers & Loyalty ─────────────────────────────────────────────
            new { Parent = "Customers & Loyalty", Title = "Customers",          Url = "/customers",          Icon = "pi pi-user",               Order = 1 },
            new { Parent = "Customers & Loyalty", Title = "Membership Levels",  Url = "/membership-levels",  Icon = "pi pi-star",               Order = 2 },
            new { Parent = "Customers & Loyalty", Title = "Coupons",            Url = "/coupons",            Icon = "pi pi-ticket",             Order = 3 },

            // ── Inventory & Purchasing ───────────────────────────────────────
            new { Parent = "Inventory & Purchasing", Title = "Raw Materials",   Url = "/raw-materials",      Icon = "pi pi-box",                Order = 1 },
            new { Parent = "Inventory & Purchasing", Title = "Suppliers",       Url = "/suppliers",          Icon = "pi pi-truck",              Order = 2 },
            new { Parent = "Inventory & Purchasing", Title = "Purchase Orders", Url = "/purchase-orders",    Icon = "pi pi-shopping-bag",       Order = 3 },
            new { Parent = "Inventory & Purchasing", Title = "Recipes",         Url = "/recipes",            Icon = "pi pi-book",               Order = 4 },

            // ── Delivery Management ──────────────────────────────────────────
            new { Parent = "Delivery Management", Title = "Delivery Staff", Url = "/delivery-staff", Icon = "pi pi-user",              Order = 1 },
            new { Parent = "Delivery Management", Title = "Deliveries",     Url = "/deliveries",     Icon = "pi pi-truck",              Order = 2 },

            // ── Employee HR ───────────────────────────────────────────────────
            new { Parent = "Employee HR", Title = "Employees",       Url = "/employees",       Icon = "pi pi-id-card",      Order = 1 },
            new { Parent = "Employee HR", Title = "Shifts",          Url = "/shifts",          Icon = "pi pi-clock",        Order = 2 },
            new { Parent = "Employee HR", Title = "Attendance",      Url = "/attendance",      Icon = "pi pi-calendar-plus",Order = 3 },
            new { Parent = "Employee HR", Title = "Leave Requests",  Url = "/leave-requests",  Icon = "pi pi-send",         Order = 4 },
            new { Parent = "Employee HR", Title = "Payroll",         Url = "/payroll",         Icon = "pi pi-wallet",       Order = 5 },

            // ── Accounting & Expenses ─────────────────────────────────────────
            new { Parent = "Accounting & Expenses", Title = "Expense Categories",  Url = "/expense-categories",  Icon = "pi pi-tags",        Order = 1 },
            new { Parent = "Accounting & Expenses", Title = "Expenses",            Url = "/expenses",            Icon = "pi pi-money-bill",  Order = 2 },
            new { Parent = "Accounting & Expenses", Title = "Tax Rules",           Url = "/tax-rules",           Icon = "pi pi-percentage",  Order = 3 },
            new { Parent = "Accounting & Expenses", Title = "Accounting Reports",  Url = "/accounting-reports",  Icon = "pi pi-chart-bar",   Order = 4 },
            new { Parent = "Accounting & Expenses", Title = "Journal Entries",     Url = "/journal-entries",     Icon = "pi pi-book",        Order = 5 },

            // ── Reports ───────────────────────────────────────────────────────
            new { Parent = "Reports", Title = "Sales Report",      Url = "/reports/sales",      Icon = "pi pi-chart-line",   Order = 1 },
            new { Parent = "Reports", Title = "Inventory Report",  Url = "/reports/inventory",  Icon = "pi pi-box",          Order = 2 },
            new { Parent = "Reports", Title = "Customer Report",   Url = "/reports/customers",  Icon = "pi pi-user",         Order = 3 },
            new { Parent = "Reports", Title = "Employee Report",   Url = "/reports/employees",  Icon = "pi pi-id-card",      Order = 4 },
            new { Parent = "Reports", Title = "VAT/Tax Report",    Url = "/reports/tax",        Icon = "pi pi-percentage",   Order = 5 },
            new { Parent = "Reports", Title = "Purchase Report",   Url = "/reports/purchases",  Icon = "pi pi-shopping-bag", Order = 6 },
            new { Parent = "Reports", Title = "Kitchen Report",    Url = "/reports/kitchen",    Icon = "pi pi-clock",        Order = 7 },
            new { Parent = "Reports", Title = "Delivery Report",   Url = "/reports/delivery",   Icon = "pi pi-truck",        Order = 8 },

            // ── Multi-Branch & Printers ───────────────────────────────────────
            new { Parent = "Multi-Branch & Printers", Title = "Stock Transfers", Url = "/stock-transfers", Icon = "pi pi-arrow-right-arrow-left", Order = 1 },
            new { Parent = "Multi-Branch & Printers", Title = "Printers",        Url = "/printers",        Icon = "pi pi-print",                  Order = 2 },
            new { Parent = "Multi-Branch & Printers", Title = "Print Jobs",      Url = "/print-jobs",      Icon = "pi pi-history",                Order = 3 },

            // ── Security & Integrations ────────────────────────────────────────
            new { Parent = "Security & Integrations", Title = "IP Restrictions", Url = "/ip-restrictions", Icon = "pi pi-shield",   Order = 1 },
            new { Parent = "Security & Integrations", Title = "Backup & Restore", Url = "/system-backup",  Icon = "pi pi-database", Order = 2 },
        };

        var allMenus = new List<Menu>(parentMenus.Values);

        foreach (var def in childDefs)
        {
            var parent = parentMenus[def.Parent];

            var existing = await db.Menus
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Title == def.Title && m.ParentMenuId == parent.Id);

            if (existing == null)
            {
                existing = new Menu
                {
                    Title        = def.Title,
                    Url          = def.Url,
                    Icon         = def.Icon,
                    MenuType     = "CHILD",
                    ParentMenuId = parent.Id,
                    CategoryId   = parent.CategoryId,
                    Level        = 2,
                    DisplayOrder = def.Order,
                    IsActive     = true,
                    IsDeleted    = false,
                    IsSystem     = true,
                    CreatedAt    = DateTime.UtcNow,
                    UpdatedAt    = DateTime.UtcNow
                };
                db.Menus.Add(existing);
                logger.LogInformation("Seeding child menu: {Title} under {Parent}", def.Title, def.Parent);
            }
            else
            {
                existing.Icon       = def.Icon;
                existing.Url        = def.Url;
                existing.CategoryId = parent.CategoryId;
                existing.IsSystem   = true;
                existing.UpdatedAt  = DateTime.UtcNow;
            }

            allMenus.Add(existing);
        }

        await db.SaveChangesAsync();

        // Reload with IDs assigned
        return await db.Menus.IgnoreQueryFilters().ToListAsync();
    }

    // ════════════════════════════════════════════════════════════════════════
    // ROLES  (generic — creates any role by name)
    // ════════════════════════════════════════════════════════════════════════

    private static async Task<Role> SeedRoleAsync(
        ApplicationDbContext db,
        ILogger logger,
        string name,
        string description,
        int hierarchyLevel)
    {
        var role = await db.Roles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Name == name);

        if (role == null)
        {
            role = new Role
            {
                Name           = name,
                Description    = description,
                HierarchyLevel = hierarchyLevel,
                IsDeleted      = false,
                IsSystem       = true,
                CreatedAt      = DateTime.UtcNow,
                UpdatedAt      = DateTime.UtcNow
            };
            db.Roles.Add(role);
        }
        else
        {
            role.IsSystem  = true;
            role.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded role: {RoleName}", name);

        return role;
    }

    // ════════════════════════════════════════════════════════════════════════
    // PERMISSIONS  (generic — assigns given permissions to a role on all menus)
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedRolePermissionsAsync(
        ApplicationDbContext db,
        ILogger logger,
        Role role,
        List<Menu> menus,
        string[] permissions)
    {
        var existing = await db.RoleMenuPermissions
            .IgnoreQueryFilters()
            .Where(p => p.RoleId == role.Id)
            .Select(p => new { p.MenuId, p.PermissionType })
            .ToListAsync();

        var existingSet = existing
            .Select(p => $"{p.MenuId}:{p.PermissionType}")
            .ToHashSet();

        int added = 0;

        foreach (var menu in menus)
        {
            foreach (var perm in permissions)
            {
                var key = $"{menu.Id}:{perm}";
                if (existingSet.Contains(key)) continue;

                db.RoleMenuPermissions.Add(new RoleMenuPermission
                {
                    RoleId         = role.Id,
                    MenuId         = menu.Id,
                    PermissionType = perm,
                    GrantedAt      = DateTime.UtcNow,
                    IsDeleted      = false,
                    CreatedAt      = DateTime.UtcNow,
                    UpdatedAt      = DateTime.UtcNow
                });
                existingSet.Add(key);
                added++;
            }
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} permissions for role '{RoleName}'.", added, role.Name);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // DEFAULT TEST USER  (user / User@123)  — demonstrates default password
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedDefaultUserAsync(
        ApplicationDbContext db, ILogger logger, Role userRole)
    {
        const string username = "user";

        var existing = await db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Username == username);

        if (existing == null)
        {
            existing = new User
            {
                Username         = username,
                Email            = "user@enterprise.com",
                PasswordHash     = BCrypt.Net.BCrypt.HashPassword("User@123"),
                FirstName        = "Default",
                LastName         = "User",
                IsActive         = true,
                IsDeleted        = false,
                IsSystem         = true,
                IsEmailConfirmed = true,
                CreatedAt        = DateTime.UtcNow,
                UpdatedAt        = DateTime.UtcNow
            };
            db.Users.Add(existing);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded default user: user / User@123");
        }

        var hasRole = await db.UserRoles.IgnoreQueryFilters()
            .AnyAsync(ur => ur.UserId == existing.Id && ur.RoleId == userRole.Id);

        if (!hasRole)
        {
            db.UserRoles.Add(new UserRole
            {
                UserId     = existing.Id,
                RoleId     = userRole.Id,
                AssignedAt = DateTime.UtcNow,
                IsDeleted  = false,
                CreatedAt  = DateTime.UtcNow,
                UpdatedAt  = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // SUPER ADMIN USER  (admin / Admin@123)
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedSuperAdminUserAsync(
        ApplicationDbContext db,
        ILogger logger,
        Role superAdminRole)
    {
        var user = await db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Username == "admin");

        if (user == null)
        {
            user = new User
            {
                Username         = "admin",
                Email            = "admin@enterprise.com",
                PasswordHash     = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                FirstName        = "Super",
                LastName         = "Admin",
                IsActive         = true,
                IsDeleted        = false,
                IsSystem         = true,
                IsEmailConfirmed = true,
                CreatedAt        = DateTime.UtcNow,
                UpdatedAt        = DateTime.UtcNow
            };
            db.Users.Add(user);
        }
        else
        {
            user.IsSystem  = true;
            user.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded SuperAdmin user: admin / Admin@123");

        var hasRole = await db.UserRoles
            .IgnoreQueryFilters()
            .AnyAsync(ur => ur.UserId == user.Id && ur.RoleId == superAdminRole.Id);

        if (!hasRole)
        {
            db.UserRoles.Add(new UserRole
            {
                UserId     = user.Id,
                RoleId     = superAdminRole.Id,
                AssignedAt = DateTime.UtcNow,
                IsDeleted  = false,
                CreatedAt  = DateTime.UtcNow,
                UpdatedAt  = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            logger.LogInformation("Assigned SuperAdmin role to user 'admin'.");
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // RESTAURANT PROFILE  (default AppSetting rows under Category = "Restaurant")
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedRestaurantProfileSettingsAsync(ApplicationDbContext db, ILogger logger)
    {
        const string category = "Restaurant";

        var defs = new[]
        {
            new { Key = "Restaurant:Name",          Value = "My Restaurant",  Description = "Restaurant display name" },
            new { Key = "Restaurant:Logo",           Value = "",               Description = "Restaurant logo URL" },
            new { Key = "Restaurant:Address",        Value = "",               Description = "Restaurant address" },
            new { Key = "Restaurant:Phone",          Value = "",               Description = "Restaurant contact phone number" },
            new { Key = "Restaurant:Email",          Value = "",               Description = "Restaurant contact email" },
            new { Key = "Restaurant:Website",        Value = "",               Description = "Restaurant website URL" },
            new { Key = "Restaurant:TaxNumber",      Value = "",               Description = "Tax registration number" },
            new { Key = "Restaurant:BIN",            Value = "",               Description = "Business Identification Number" },
            new { Key = "Restaurant:VAT",            Value = "",               Description = "VAT registration number" },
            new { Key = "Restaurant:Currency",       Value = "BDT",            Description = "Default currency code" },
            new { Key = "Restaurant:TimeZone",       Value = "Asia/Dhaka",     Description = "Restaurant operating timezone" },
            new { Key = "Restaurant:OpeningHours",   Value = "10:00-22:00",    Description = "Default opening hours" },
        };

        var existingKeys = await db.AppSettings
            .IgnoreQueryFilters()
            .Where(s => s.Category == category)
            .Select(s => s.SettingKey)
            .ToListAsync();

        var existingSet = existingKeys.ToHashSet();
        int added = 0;

        foreach (var def in defs)
        {
            if (existingSet.Contains(def.Key)) continue;

            db.AppSettings.Add(new AppSetting
            {
                SettingKey   = def.Key,
                SettingValue = def.Value,
                Description  = def.Description,
                Category     = category,
                IsEncrypted  = false,
                IsReadonly   = false,
                IsDeleted    = false,
                CreatedAt    = DateTime.UtcNow,
                UpdatedAt    = DateTime.UtcNow
            });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} restaurant profile settings.", added);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // MEMBERSHIP LEVELS  (default Bronze/Silver/Gold tiers)
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedMembershipLevelsAsync(ApplicationDbContext db, ILogger logger)
    {
        var defs = new[]
        {
            new { Name = "Bronze", MinPoints = 0,    Discount = 0m,   Order = 1 },
            new { Name = "Silver", MinPoints = 500,  Discount = 2.5m, Order = 2 },
            new { Name = "Gold",   MinPoints = 2000, Discount = 5m,   Order = 3 },
        };

        int added = 0;

        foreach (var def in defs)
        {
            var existing = await db.MembershipLevels
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Name == def.Name);

            if (existing == null)
            {
                db.MembershipLevels.Add(new MembershipLevel
                {
                    Name              = def.Name,
                    MinPointsRequired = def.MinPoints,
                    DiscountPercent   = def.Discount,
                    DisplayOrder      = def.Order,
                    IsActive          = true,
                    IsDeleted         = false,
                    CreatedAt         = DateTime.UtcNow,
                    UpdatedAt         = DateTime.UtcNow
                });
                added++;
            }
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} membership levels.", added);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // LOYALTY SETTINGS  (default AppSetting rows under Category = "Loyalty")
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedLoyaltySettingsAsync(ApplicationDbContext db, ILogger logger)
    {
        const string category = "Loyalty";

        var defs = new[]
        {
            new { Key = "Loyalty:PointsPerCurrencyUnit", Value = "1",    Description = "Loyalty points earned per 100 currency units spent" },
            new { Key = "Loyalty:PointValue",             Value = "0.01", Description = "Currency value of a single redeemed loyalty point" },
            new { Key = "Loyalty:ReferralBonusPoints",    Value = "50",   Description = "Flat bonus points awarded to a referrer on the referred customer's first paid order" },
            new { Key = "Loyalty:BirthdayBonusPoints",    Value = "100",  Description = "Bonus points granted on a customer's birthday" },
        };

        var existingKeys = await db.AppSettings
            .IgnoreQueryFilters()
            .Where(s => s.Category == category)
            .Select(s => s.SettingKey)
            .ToListAsync();

        var existingSet = existingKeys.ToHashSet();
        int added = 0;

        foreach (var def in defs)
        {
            if (existingSet.Contains(def.Key)) continue;

            db.AppSettings.Add(new AppSetting
            {
                SettingKey   = def.Key,
                SettingValue = def.Value,
                Description  = def.Description,
                Category     = category,
                IsEncrypted  = false,
                IsReadonly   = false,
                IsDeleted    = false,
                CreatedAt    = DateTime.UtcNow,
                UpdatedAt    = DateTime.UtcNow
            });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} loyalty settings.", added);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // DELIVERY SETTINGS  (default AppSetting rows under Category = "Delivery")
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedDeliverySettingsAsync(ApplicationDbContext db, ILogger logger)
    {
        const string category = "Delivery";

        var defs = new[]
        {
            new { Key = "Delivery:FlatCharge", Value = "50", Description = "Flat delivery charge applied to DELIVERY-type orders when sent to the kitchen" },
        };

        var existingKeys = await db.AppSettings
            .IgnoreQueryFilters()
            .Where(s => s.Category == category)
            .Select(s => s.SettingKey)
            .ToListAsync();

        var existingSet = existingKeys.ToHashSet();
        int added = 0;

        foreach (var def in defs)
        {
            if (existingSet.Contains(def.Key)) continue;

            db.AppSettings.Add(new AppSetting
            {
                SettingKey   = def.Key,
                SettingValue = def.Value,
                Description  = def.Description,
                Category     = category,
                IsEncrypted  = false,
                IsReadonly   = false,
                IsDeleted    = false,
                CreatedAt    = DateTime.UtcNow,
                UpdatedAt    = DateTime.UtcNow
            });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} delivery settings.", added);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // PAYROLL SETTINGS  (default AppSetting rows under Category = "Payroll")
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedPayrollSettingsAsync(ApplicationDbContext db, ILogger logger)
    {
        const string category = "Payroll";

        var defs = new[]
        {
            new { Key = "Payroll:WorkingDaysPerMonth", Value = "26", Description = "Working days per month used to derive a per-day salary rate for payroll deductions/overtime fallback" },
        };

        var existingKeys = await db.AppSettings
            .IgnoreQueryFilters()
            .Where(s => s.Category == category)
            .Select(s => s.SettingKey)
            .ToListAsync();

        var existingSet = existingKeys.ToHashSet();
        int added = 0;

        foreach (var def in defs)
        {
            if (existingSet.Contains(def.Key)) continue;

            db.AppSettings.Add(new AppSetting
            {
                SettingKey   = def.Key,
                SettingValue = def.Value,
                Description  = def.Description,
                Category     = category,
                IsEncrypted  = false,
                IsReadonly   = false,
                IsDeleted    = false,
                CreatedAt    = DateTime.UtcNow,
                UpdatedAt    = DateTime.UtcNow
            });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} payroll settings.", added);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // EXPENSE CATEGORIES  (default lookup rows)
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedExpenseCategoriesAsync(ApplicationDbContext db, ILogger logger)
    {
        var defs = new[]
        {
            "Rent", "Electricity", "Internet", "Gas", "Salary", "Marketing"
        };

        int added = 0;

        foreach (var name in defs)
        {
            var existing = await db.ExpenseCategories
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Name == name);

            if (existing == null)
            {
                db.ExpenseCategories.Add(new ExpenseCategory
                {
                    Name      = name,
                    IsActive  = true,
                    IsDeleted = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
                added++;
            }
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} expense categories.", added);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // DEFAULT TAX RULE  (Standard VAT, 15%, global, IsDefault)
    // ════════════════════════════════════════════════════════════════════════

    private static async Task SeedDefaultTaxRuleAsync(ApplicationDbContext db, ILogger logger)
    {
        const string name = "Standard VAT";

        var existing = await db.TaxRules
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Name == name && t.BranchId == null);

        if (existing == null)
        {
            db.TaxRules.Add(new TaxRule
            {
                Name        = name,
                RuleType    = "VAT",
                RatePercent = 15m,
                BranchId    = null,
                IsDefault   = true,
                IsActive    = true,
                CreatedAt   = DateTime.UtcNow,
                UpdatedAt   = DateTime.UtcNow,
                IsDeleted   = false
            });
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded default tax rule: {Name} (15%)", name);
        }
    }
}
