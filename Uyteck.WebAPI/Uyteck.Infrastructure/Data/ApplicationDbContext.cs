using System;
using System.Collections.Generic;
using Uyteck.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Uyteck.Infrastructure.Data;

public partial class ApplicationDbContext : DbContext
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<Menu> Menus { get; set; }

    public virtual DbSet<MenuCategory> MenuCategories { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<RoleMenuPermission> RoleMenuPermissions { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    public virtual DbSet<UserSession> UserSessions { get; set; }

    public virtual DbSet<UserVerificationToken> UserVerificationTokens { get; set; }

    public virtual DbSet<RefreshToken> RefreshTokens { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<AppSetting> AppSettings { get; set; }

    public virtual DbSet<Branch> Branches { get; set; }

    public virtual DbSet<MenuItemCategory> MenuItemCategories { get; set; }

    public virtual DbSet<MenuItem> MenuItems { get; set; }

    public virtual DbSet<MenuItemVariant> MenuItemVariants { get; set; }

    public virtual DbSet<Addon> Addons { get; set; }

    public virtual DbSet<MenuItemAddon> MenuItemAddons { get; set; }

    public virtual DbSet<RestaurantTable> RestaurantTables { get; set; }

    public virtual DbSet<Reservation> Reservations { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderItem> OrderItems { get; set; }

    public virtual DbSet<OrderItemAddon> OrderItemAddons { get; set; }

    public virtual DbSet<Customer> Customers { get; set; }

    public virtual DbSet<MembershipLevel> MembershipLevels { get; set; }

    public virtual DbSet<Coupon> Coupons { get; set; }

    public virtual DbSet<CouponRedemption> CouponRedemptions { get; set; }

    public virtual DbSet<RawMaterial> RawMaterials { get; set; }

    public virtual DbSet<StockMovement> StockMovements { get; set; }

    public virtual DbSet<Supplier> Suppliers { get; set; }

    public virtual DbSet<PurchaseOrder> PurchaseOrders { get; set; }

    public virtual DbSet<PurchaseOrderItem> PurchaseOrderItems { get; set; }

    public virtual DbSet<PurchaseReturn> PurchaseReturns { get; set; }

    public virtual DbSet<Recipe> Recipes { get; set; }

    public virtual DbSet<RecipeIngredient> RecipeIngredients { get; set; }

    public virtual DbSet<DeliveryPerson> DeliveryPersons { get; set; }

    public virtual DbSet<Delivery> Deliveries { get; set; }

    public virtual DbSet<EmployeeProfile> EmployeeProfiles { get; set; }

    public virtual DbSet<Shift> Shifts { get; set; }

    public virtual DbSet<ShiftAssignment> ShiftAssignments { get; set; }

    public virtual DbSet<Attendance> Attendances { get; set; }

    public virtual DbSet<LeaveRequest> LeaveRequests { get; set; }

    public virtual DbSet<Payroll> Payrolls { get; set; }

    public virtual DbSet<ExpenseCategory> ExpenseCategories { get; set; }

    public virtual DbSet<Expense> Expenses { get; set; }

    public virtual DbSet<TaxRule> TaxRules { get; set; }

    public virtual DbSet<JournalEntry> JournalEntries { get; set; }

    public virtual DbSet<StockTransfer> StockTransfers { get; set; }

    public virtual DbSet<Printer> Printers { get; set; }

    public virtual DbSet<PrintJob> PrintJobs { get; set; }

    public virtual DbSet<IpRestrictionRule> IpRestrictionRules { get; set; }

    public virtual DbSet<PaymentTransaction> PaymentTransactions { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Suppress PendingModelChangesWarning: NpgsqlDataSourceBuilder (runtime) produces
        // slightly different internal type-mapping metadata than a plain connection string
        // (used by the design-time factory). The schema is always correct — this is a
        // hash-only difference. Applied here so it works for both runtime and migration tools.
        optionsBuilder.ConfigureWarnings(w =>
            w.Ignore(RelationalEventId.PendingModelChangesWarning));

        // Connection string is configured via DI in Program.cs using appsettings.json.
        // Fallback here is only for design-time tooling (migrations / scaffolding).
        if (!optionsBuilder.IsConfigured)
        {
#pragma warning disable CS1030
#warning Design-time fallback: move connection string to appsettings.json before production deploy.
#pragma warning restore CS1030
            optionsBuilder.UseNpgsql(
                "Host=localhost;Port=5432;Database=UyteckRmsDb;Username=postgres;Password=Pass@123;SSLMode=Disable;Trust Server Certificate=true;");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("audit_logs_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.User).WithMany(p => p.AuditLogs)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("audit_logs_user_id_fkey");
        });

        

        

        modelBuilder.Entity<MenuCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("menu_categories_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
        });

        modelBuilder.Entity<Menu>(entity =>
        {
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.HasKey(e => e.Id).HasName("menus_pkey");

            entity.HasIndex(e => e.IsActive, "idx_menus_is_active").HasFilter("(is_deleted = false)");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.IsSystem).HasDefaultValue(false);
            entity.Property(e => e.Level).HasDefaultValue(1);
            entity.Property(e => e.MenuType).HasDefaultValueSql("'CHILD'::character varying");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.ParentMenu).WithMany(p => p.InverseParentMenu)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("menus_parent_menu_id_fkey");

            entity.HasOne(d => d.Category).WithMany(p => p.Menus)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("menus_category_id_fkey");
        });

        

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.HasKey(e => e.Id).HasName("roles_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.HierarchyLevel).HasDefaultValue(0);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.IsSystem).HasDefaultValue(false);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.ParentRole).WithMany(p => p.InverseParentRole)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("roles_parent_role_id_fkey");
        });

        modelBuilder.Entity<RoleMenuPermission>(entity =>
        {
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.HasKey(e => e.Id).HasName("role_menu_permissions_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.GrantedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.GrantedByNavigation).WithMany(p => p.RoleMenuPermissions)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("role_menu_permissions_granted_by_fkey");

            // Cascade: deleting a Menu or Role removes its permissions automatically
            entity.HasOne(d => d.Menu).WithMany(p => p.RoleMenuPermissions)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("role_menu_permissions_menu_id_fkey");

            entity.HasOne(d => d.Role).WithMany(p => p.RoleMenuPermissions)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("role_menu_permissions_role_id_fkey");
        });

        

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.HasKey(e => e.Id).HasName("users_pkey");

            entity.HasIndex(e => e.IsActive, "idx_users_is_active").HasFilter("(is_deleted = false)");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.IsSystem).HasDefaultValue(false);
            entity.Property(e => e.IsEmailConfirmed).HasDefaultValue(true);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("user_roles_pkey");

            entity.Property(e => e.AssignedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.AssignedByNavigation).WithMany(p => p.UserRoleAssignedByNavigations)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("user_roles_assigned_by_fkey");

            // Cascade: deleting a Role or User removes their UserRole rows automatically
            entity.HasOne(d => d.Role).WithMany(p => p.UserRoles)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("user_roles_role_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.UserRoleUsers)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("user_roles_user_id_fkey");
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("user_sessions_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.User).WithMany(p => p.UserSessions)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("user_sessions_user_id_fkey");
        });

        modelBuilder.Entity<UserVerificationToken>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => new { e.UserId, e.TokenType });

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsUsed).HasDefaultValue(false);

            entity.HasOne(e => e.User)
                  .WithMany()
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ── RefreshToken ──────────────────────────────────────────────────────
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.User)
                  .WithMany(u => u.RefreshTokens)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Notification ──────────────────────────────────────────────────────
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasQueryFilter(e => e.IsDeleted == false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsRead).HasDefaultValue(false);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.NotificationType).HasDefaultValueSql("'INFO'::character varying");

            entity.HasOne(e => e.User)
                  .WithMany(u => u.Notifications)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ── AppSetting ────────────────────────────────────────────────────────
        modelBuilder.Entity<AppSetting>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasQueryFilter(e => e.IsDeleted == false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsEncrypted).HasDefaultValue(false);
            entity.Property(e => e.IsReadonly).HasDefaultValue(false);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        // ── User extended fields ──────────────────────────────────────────────
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.FailedLoginAttempts).HasDefaultValue(0);
            entity.Property(e => e.IsTwoFactorEnabled).HasDefaultValue(false);
            entity.Property(e => e.IsPhoneConfirmed).HasDefaultValue(false);
            entity.Property(e => e.MustChangePassword).HasDefaultValue(false);
        });

        // ── Branch ────────────────────────────────────────────────────────────
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("branches_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.ManagerUser).WithMany(p => p.ManagedBranches)
                .HasForeignKey(d => d.ManagerUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("branches_manager_user_id_fkey");
        });

        // ── MenuItemCategory ─────────────────────────────────────────────────
        modelBuilder.Entity<MenuItemCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("menu_item_categories_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Branch).WithMany(p => p.MenuItemCategories)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("menu_item_categories_branch_id_fkey");
        });

        // ── MenuItem ──────────────────────────────────────────────────────────
        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("menu_items_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.TaxPercent).HasDefaultValue(0m);
            entity.Property(e => e.VatPercent).HasDefaultValue(0m);
            entity.Property(e => e.Availability).HasDefaultValueSql("'AVAILABLE'::character varying");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Category).WithMany(p => p.MenuItems)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("menu_items_category_id_fkey");

            entity.HasOne(d => d.Branch).WithMany(p => p.MenuItems)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("menu_items_branch_id_fkey");
        });

        // ── MenuItemVariant ───────────────────────────────────────────────────
        modelBuilder.Entity<MenuItemVariant>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("menu_item_variants_pkey");

            entity.Property(e => e.IsDefault).HasDefaultValue(false);
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);

            entity.HasOne(d => d.MenuItem).WithMany(p => p.Variants)
                .HasForeignKey(d => d.MenuItemId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("menu_item_variants_menu_item_id_fkey");
        });

        // ── Addon ─────────────────────────────────────────────────────────────
        modelBuilder.Entity<Addon>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("addons_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        // ── MenuItemAddon ─────────────────────────────────────────────────────
        modelBuilder.Entity<MenuItemAddon>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("menu_item_addons_pkey");

            entity.HasOne(d => d.MenuItem).WithMany(p => p.MenuItemAddons)
                .HasForeignKey(d => d.MenuItemId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("menu_item_addons_menu_item_id_fkey");

            entity.HasOne(d => d.Addon).WithMany(p => p.MenuItemAddons)
                .HasForeignKey(d => d.AddonId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("menu_item_addons_addon_id_fkey");
        });

        // ── RestaurantTable ───────────────────────────────────────────────────
        modelBuilder.Entity<RestaurantTable>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("restaurant_tables_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'AVAILABLE'::character varying");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Branch).WithMany(p => p.RestaurantTables)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("restaurant_tables_branch_id_fkey");

            // Self-referencing FK for table merging — Restrict avoids multiple-cascade-paths errors.
            entity.HasOne(d => d.MergedIntoTable).WithMany(p => p.MergedFromTables)
                .HasForeignKey(d => d.MergedIntoTableId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("restaurant_tables_merged_into_table_id_fkey");
        });

        // ── Reservation ───────────────────────────────────────────────────────
        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("reservations_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'PENDING'::character varying");
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Table).WithMany(p => p.Reservations)
                .HasForeignKey(d => d.TableId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("reservations_table_id_fkey");

            entity.HasOne(d => d.Branch).WithMany(p => p.Reservations)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("reservations_branch_id_fkey");
        });

        // ── Order ─────────────────────────────────────────────────────────────
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("orders_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.OrderType).HasDefaultValueSql("'DINE_IN'::character varying");
            entity.Property(e => e.Status).HasDefaultValueSql("'DRAFT'::character varying");
            entity.Property(e => e.DiscountAmount).HasDefaultValue(0m);
            entity.Property(e => e.ServiceChargeAmount).HasDefaultValue(0m);
            entity.Property(e => e.TaxAmount).HasDefaultValue(0m);
            entity.Property(e => e.VatAmount).HasDefaultValue(0m);
            entity.Property(e => e.TipAmount).HasDefaultValue(0m);
            entity.Property(e => e.RoundOffAmount).HasDefaultValue(0m);
            entity.Property(e => e.PaymentStatus).HasDefaultValueSql("'UNPAID'::character varying");
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Branch).WithMany(p => p.Orders)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("orders_branch_id_fkey");

            entity.HasOne(d => d.Table).WithMany(p => p.Orders)
                .HasForeignKey(d => d.TableId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("orders_table_id_fkey");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Orders)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("orders_created_by_user_id_fkey");

            entity.HasOne(d => d.Customer).WithMany(p => p.Orders)
                .HasForeignKey(d => d.CustomerId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("orders_customer_id_fkey");
        });

        // ── OrderItem ─────────────────────────────────────────────────────────
        // Child of Order — no own IsDeleted/query filter; relies on Order's filter + cascade delete.
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("order_items_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.KitchenStatus).HasDefaultValueSql("'NEW'::character varying");
            entity.Property(e => e.Priority).HasDefaultValueSql("'NORMAL'::character varying");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("order_items_order_id_fkey");

            entity.HasOne(d => d.MenuItem).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("order_items_menu_item_id_fkey");

            entity.HasOne(d => d.MenuItemVariant).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.MenuItemVariantId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("order_items_menu_item_variant_id_fkey");
        });

        // ── OrderItemAddon ────────────────────────────────────────────────────
        // Child of OrderItem (which cascades from Order) — no own IsDeleted column.
        modelBuilder.Entity<OrderItemAddon>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("order_item_addons_pkey");

            entity.HasOne(d => d.OrderItem).WithMany(p => p.OrderItemAddons)
                .HasForeignKey(d => d.OrderItemId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("order_item_addons_order_item_id_fkey");

            entity.HasOne(d => d.Addon).WithMany(p => p.OrderItemAddons)
                .HasForeignKey(d => d.AddonId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("order_item_addons_addon_id_fkey");
        });

        // ── MembershipLevel ──────────────────────────────────────────────────
        modelBuilder.Entity<MembershipLevel>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("membership_levels_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.MinPointsRequired).HasDefaultValue(0);
            entity.Property(e => e.DiscountPercent).HasDefaultValue(0m);
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        // ── Customer ──────────────────────────────────────────────────────────
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("customers_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.LoyaltyPoints).HasDefaultValue(0);
            entity.Property(e => e.WalletBalance).HasDefaultValue(0m);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.MembershipLevel).WithMany(p => p.Customers)
                .HasForeignKey(d => d.MembershipLevelId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("customers_membership_level_id_fkey");

            // Self-referencing FK for referrals — Restrict avoids multiple-cascade-paths errors.
            entity.HasOne(d => d.ReferredByCustomer).WithMany(p => p.ReferredCustomers)
                .HasForeignKey(d => d.ReferredByCustomerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("customers_referred_by_customer_id_fkey");
        });

        // ── Coupon ────────────────────────────────────────────────────────────
        modelBuilder.Entity<Coupon>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("coupons_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DiscountType).HasDefaultValueSql("'PERCENT'::character varying");
            entity.Property(e => e.PromotionType).HasDefaultValueSql("'STANDARD'::character varying");
            entity.Property(e => e.UsedCount).HasDefaultValue(0);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Branch).WithMany(p => p.Coupons)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("coupons_branch_id_fkey");
        });

        // ── CouponRedemption ──────────────────────────────────────────────────
        modelBuilder.Entity<CouponRedemption>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("coupon_redemptions_pkey");

            entity.Property(e => e.RedeemedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.Coupon).WithMany(p => p.CouponRedemptions)
                .HasForeignKey(d => d.CouponId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("coupon_redemptions_coupon_id_fkey");

            entity.HasOne(d => d.Order).WithMany(p => p.CouponRedemptions)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("coupon_redemptions_order_id_fkey");

            entity.HasOne(d => d.Customer).WithMany(p => p.CouponRedemptions)
                .HasForeignKey(d => d.CustomerId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("coupon_redemptions_customer_id_fkey");
        });

        // ── RawMaterial ───────────────────────────────────────────────────────
        modelBuilder.Entity<RawMaterial>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("raw_materials_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.CurrentStock).HasDefaultValue(0m);
            entity.Property(e => e.ReorderLevel).HasDefaultValue(0m);
            entity.Property(e => e.CostPerUnit).HasDefaultValue(0m);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Branch).WithMany(p => p.RawMaterials)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("raw_materials_branch_id_fkey");
        });

        // ── StockMovement ─────────────────────────────────────────────────────
        // Append-only ledger — no IsDeleted/query filter, rows are never updated/removed.
        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("stock_movements_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.RawMaterial).WithMany(p => p.StockMovements)
                .HasForeignKey(d => d.RawMaterialId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("stock_movements_raw_material_id_fkey");

            entity.HasOne(d => d.Branch).WithMany(p => p.StockMovements)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("stock_movements_branch_id_fkey");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.StockMovements)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("stock_movements_created_by_user_id_fkey");
        });

        // ── Supplier ──────────────────────────────────────────────────────────
        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("suppliers_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        // ── PurchaseOrder ─────────────────────────────────────────────────────
        modelBuilder.Entity<PurchaseOrder>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("purchase_orders_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'DRAFT'::character varying");
            entity.Property(e => e.PaymentStatus).HasDefaultValueSql("'UNPAID'::character varying");
            entity.Property(e => e.TotalAmount).HasDefaultValue(0m);
            entity.Property(e => e.PaidAmount).HasDefaultValue(0m);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Supplier).WithMany(p => p.PurchaseOrders)
                .HasForeignKey(d => d.SupplierId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("purchase_orders_supplier_id_fkey");

            entity.HasOne(d => d.Branch).WithMany(p => p.PurchaseOrders)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("purchase_orders_branch_id_fkey");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.PurchaseOrders)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("purchase_orders_created_by_user_id_fkey");
        });

        // ── PurchaseOrderItem ─────────────────────────────────────────────────
        // Child of PurchaseOrder — no own IsDeleted, relies on parent's query filter + cascade delete.
        modelBuilder.Entity<PurchaseOrderItem>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("purchase_order_items_pkey");

            entity.Property(e => e.QuantityReceived).HasDefaultValue(0m);

            entity.HasOne(d => d.PurchaseOrder).WithMany(p => p.Items)
                .HasForeignKey(d => d.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("purchase_order_items_purchase_order_id_fkey");

            entity.HasOne(d => d.RawMaterial).WithMany(p => p.PurchaseOrderItems)
                .HasForeignKey(d => d.RawMaterialId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("purchase_order_items_raw_material_id_fkey");
        });

        // ── PurchaseReturn ────────────────────────────────────────────────────
        modelBuilder.Entity<PurchaseReturn>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("purchase_returns_pkey");

            entity.Property(e => e.ReturnDate).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.PurchaseOrder).WithMany(p => p.PurchaseReturns)
                .HasForeignKey(d => d.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("purchase_returns_purchase_order_id_fkey");

            entity.HasOne(d => d.RawMaterial).WithMany(p => p.PurchaseReturns)
                .HasForeignKey(d => d.RawMaterialId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("purchase_returns_raw_material_id_fkey");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.PurchaseReturns)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("purchase_returns_created_by_user_id_fkey");
        });

        // ── Recipe ────────────────────────────────────────────────────────────
        modelBuilder.Entity<Recipe>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("recipes_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.MenuItem).WithOne(p => p.Recipe)
                .HasForeignKey<Recipe>(d => d.MenuItemId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("recipes_menu_item_id_fkey");
        });

        // ── RecipeIngredient ──────────────────────────────────────────────────
        // Child of Recipe — replace-all-on-update, cascade delete.
        modelBuilder.Entity<RecipeIngredient>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("recipe_ingredients_pkey");

            entity.HasOne(d => d.Recipe).WithMany(p => p.Ingredients)
                .HasForeignKey(d => d.RecipeId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("recipe_ingredients_recipe_id_fkey");

            entity.HasOne(d => d.RawMaterial).WithMany(p => p.RecipeIngredients)
                .HasForeignKey(d => d.RawMaterialId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("recipe_ingredients_raw_material_id_fkey");
        });

        // ── DeliveryPerson ────────────────────────────────────────────────────
        modelBuilder.Entity<DeliveryPerson>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("delivery_persons_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.CurrentStatus).HasDefaultValueSql("'AVAILABLE'::character varying");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Branch).WithMany(p => p.DeliveryPersons)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("delivery_persons_branch_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.DeliveryPersons)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("delivery_persons_user_id_fkey");
        });

        // ── Delivery ──────────────────────────────────────────────────────────
        // One delivery per order (unique OrderId). No own IsDeleted/query filter — relies on Order's filter.
        modelBuilder.Entity<Delivery>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("deliveries_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'PENDING'::character varying");
            entity.Property(e => e.DeliveryCharge).HasDefaultValue(0m);

            entity.HasOne(d => d.Order).WithOne(p => p.Delivery)
                .HasForeignKey<Delivery>(d => d.OrderId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("deliveries_order_id_fkey");

            entity.HasOne(d => d.DeliveryPerson).WithMany(p => p.Deliveries)
                .HasForeignKey(d => d.DeliveryPersonId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("deliveries_delivery_person_id_fkey");
        });

        // ── EmployeeProfile ───────────────────────────────────────────────────
        modelBuilder.Entity<EmployeeProfile>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("employee_profiles_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.User).WithOne(p => p.EmployeeProfile)
                .HasForeignKey<EmployeeProfile>(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("employee_profiles_user_id_fkey");

            entity.HasOne(d => d.Branch).WithMany(p => p.EmployeeProfiles)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("employee_profiles_branch_id_fkey");
        });

        // ── Shift ─────────────────────────────────────────────────────────────
        modelBuilder.Entity<Shift>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("shifts_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.Branch).WithMany(p => p.Shifts)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("shifts_branch_id_fkey");
        });

        // ── ShiftAssignment ───────────────────────────────────────────────────
        // Unique (EmployeeProfileId, Date) — one shift assignment per employee per day.
        modelBuilder.Entity<ShiftAssignment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("shift_assignments_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.EmployeeProfile).WithMany(p => p.ShiftAssignments)
                .HasForeignKey(d => d.EmployeeProfileId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("shift_assignments_employee_profile_id_fkey");

            entity.HasOne(d => d.Shift).WithMany(p => p.ShiftAssignments)
                .HasForeignKey(d => d.ShiftId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("shift_assignments_shift_id_fkey");
        });

        // ── Attendance ────────────────────────────────────────────────────────
        // Unique (EmployeeProfileId, Date) — one attendance row per employee per day.
        modelBuilder.Entity<Attendance>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("attendances_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'ABSENT'::character varying");
            entity.Property(e => e.OvertimeHours).HasDefaultValue(0m);

            entity.HasOne(d => d.EmployeeProfile).WithMany(p => p.Attendances)
                .HasForeignKey(d => d.EmployeeProfileId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("attendances_employee_profile_id_fkey");
        });

        // ── LeaveRequest ──────────────────────────────────────────────────────
        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("leave_requests_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'PENDING'::character varying");

            entity.HasOne(d => d.EmployeeProfile).WithMany(p => p.LeaveRequests)
                .HasForeignKey(d => d.EmployeeProfileId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("leave_requests_employee_profile_id_fkey");

            entity.HasOne(d => d.ApprovedByUser).WithMany(p => p.ApprovedLeaveRequests)
                .HasForeignKey(d => d.ApprovedByUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("leave_requests_approved_by_user_id_fkey");
        });

        // ── Payroll ───────────────────────────────────────────────────────────
        // Unique (EmployeeProfileId, PeriodMonth, PeriodYear) — one payroll row per employee per period.
        modelBuilder.Entity<Payroll>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("payrolls_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'DRAFT'::character varying");
            entity.Property(e => e.OvertimeAmount).HasDefaultValue(0m);
            entity.Property(e => e.Deductions).HasDefaultValue(0m);
            entity.Property(e => e.Bonus).HasDefaultValue(0m);

            entity.HasOne(d => d.EmployeeProfile).WithMany(p => p.Payrolls)
                .HasForeignKey(d => d.EmployeeProfileId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("payrolls_employee_profile_id_fkey");
        });

        // ── ExpenseCategory ───────────────────────────────────────────────────
        modelBuilder.Entity<ExpenseCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("expense_categories_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        // ── Expense ───────────────────────────────────────────────────────────
        modelBuilder.Entity<Expense>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("expenses_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'PENDING'::character varying");
            entity.Property(e => e.IsRecurring).HasDefaultValue(false);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.ExpenseCategory).WithMany(p => p.Expenses)
                .HasForeignKey(d => d.ExpenseCategoryId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("expenses_expense_category_id_fkey");

            entity.HasOne(d => d.Branch).WithMany(p => p.Expenses)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("expenses_branch_id_fkey");

            entity.HasOne(d => d.ApprovedByUser).WithMany(p => p.ApprovedExpenses)
                .HasForeignKey(d => d.ApprovedByUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("expenses_approved_by_user_id_fkey");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.CreatedExpenses)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("expenses_created_by_user_id_fkey");
        });

        // ── TaxRule ───────────────────────────────────────────────────────────
        modelBuilder.Entity<TaxRule>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("tax_rules_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.RuleType).HasDefaultValueSql("'VAT'::character varying");
            entity.Property(e => e.IsDefault).HasDefaultValue(false);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Branch).WithMany(p => p.TaxRules)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("tax_rules_branch_id_fkey");
        });

        // ── JournalEntry ──────────────────────────────────────────────────────
        // Append-only ledger — no IsDeleted/query filter, rows are never updated/removed.
        modelBuilder.Entity<JournalEntry>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("journal_entries_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.JournalEntries)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("journal_entries_created_by_user_id_fkey");
        });

        // ── StockTransfer ─────────────────────────────────────────────────────
        // Inter-branch stock transfer workflow (PENDING→APPROVED→IN_TRANSIT→RECEIVED, or CANCELLED).
        modelBuilder.Entity<StockTransfer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("stock_transfers_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'PENDING'::character varying");

            entity.HasOne(d => d.FromBranch).WithMany(p => p.StockTransfersFrom)
                .HasForeignKey(d => d.FromBranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("stock_transfers_from_branch_id_fkey");

            entity.HasOne(d => d.ToBranch).WithMany(p => p.StockTransfersTo)
                .HasForeignKey(d => d.ToBranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("stock_transfers_to_branch_id_fkey");

            entity.HasOne(d => d.FromRawMaterial).WithMany(p => p.StockTransfers)
                .HasForeignKey(d => d.FromRawMaterialId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("stock_transfers_from_raw_material_id_fkey");

            entity.HasOne(d => d.RequestedByUser).WithMany(p => p.RequestedStockTransfers)
                .HasForeignKey(d => d.RequestedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("stock_transfers_requested_by_user_id_fkey");

            entity.HasOne(d => d.ApprovedByUser).WithMany(p => p.ApprovedStockTransfers)
                .HasForeignKey(d => d.ApprovedByUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("stock_transfers_approved_by_user_id_fkey");
        });

        // ── Printer ───────────────────────────────────────────────────────────
        // "Only one default per (BranchId, PrinterType)" is enforced in PrinterService, not here.
        modelBuilder.Entity<Printer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("printers_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsDefault).HasDefaultValue(false);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne(d => d.Branch).WithMany(p => p.Printers)
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("printers_branch_id_fkey");
        });

        // ── PrintJob ──────────────────────────────────────────────────────────
        // Append-only audit/queue trail — no IsDeleted/query filter, mirrors JournalEntry.
        modelBuilder.Entity<PrintJob>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("print_jobs_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'QUEUED'::character varying");

            entity.HasOne(d => d.Printer).WithMany(p => p.PrintJobs)
                .HasForeignKey(d => d.PrinterId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("print_jobs_printer_id_fkey");
        });

        // ── IpRestrictionRule ─────────────────────────────────────────────────
        modelBuilder.Entity<IpRestrictionRule>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ip_restriction_rules_pkey");
            entity.HasQueryFilter(e => e.IsDeleted == false);

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
        });

        // ── PaymentTransaction ────────────────────────────────────────────────
        modelBuilder.Entity<PaymentTransaction>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("payment_transactions_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasDefaultValueSql("'PENDING'::character varying");

            entity.HasOne(d => d.Order).WithMany(p => p.PaymentTransactions)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("payment_transactions_order_id_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
