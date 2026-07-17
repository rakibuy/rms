namespace Uyteck.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IRoleRepository Roles { get; }
    IMenuRepository Menus { get; }
    IRoleMenuPermissionRepository RoleMenuPermissions { get; }
    IBranchRepository Branches { get; }
    IMenuItemCategoryRepository MenuItemCategories { get; }
    IMenuItemRepository MenuItems { get; }
    IAddonRepository Addons { get; }
    ITableRepository Tables { get; }
    IReservationRepository Reservations { get; }
    IOrderRepository Orders { get; }
    ICustomerRepository Customers { get; }
    IMembershipLevelRepository MembershipLevels { get; }
    ICouponRepository Coupons { get; }
    IRawMaterialRepository RawMaterials { get; }
    ISupplierRepository Suppliers { get; }
    IPurchaseOrderRepository PurchaseOrders { get; }
    IRecipeRepository Recipes { get; }
    IDeliveryPersonRepository DeliveryPersons { get; }
    IDeliveryRepository Deliveries { get; }
    IEmployeeProfileRepository EmployeeProfiles { get; }
    IExpenseRepository Expenses { get; }
    IStockTransferRepository StockTransfers { get; }


    IRepository<T> Repository<T>() where T : class;

    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
