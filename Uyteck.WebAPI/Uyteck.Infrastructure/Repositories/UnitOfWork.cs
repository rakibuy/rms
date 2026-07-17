// ============================================
// UnitOfWork.cs
// ============================================
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace Uyteck.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IDbContextTransaction? _transaction;
    private readonly Dictionary<Type, object> _repositories = new();

    private IUserRepository? _users;
    private IRoleRepository? _roles;
    private IMenuRepository? _menus;
    private IRoleMenuPermissionRepository? _roleMenuPermissions;
    private IBranchRepository? _branches;
    private IMenuItemCategoryRepository? _menuItemCategories;
    private IMenuItemRepository? _menuItems;
    private IAddonRepository? _addons;
    private ITableRepository? _tables;
    private IReservationRepository? _reservations;
    private IOrderRepository? _orders;
    private ICustomerRepository? _customers;
    private IMembershipLevelRepository? _membershipLevels;
    private ICouponRepository? _coupons;
    private IRawMaterialRepository? _rawMaterials;
    private ISupplierRepository? _suppliers;
    private IPurchaseOrderRepository? _purchaseOrders;
    private IRecipeRepository? _recipes;
    private IDeliveryPersonRepository? _deliveryPersons;
    private IDeliveryRepository? _deliveries;
    private IEmployeeProfileRepository? _employeeProfiles;
    private IExpenseRepository? _expenses;
    private IStockTransferRepository? _stockTransfers;


    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users =>
        _users ??= new UserRepository(_context);

    public IRoleRepository Roles =>
        _roles ??= new RoleRepository(_context);

    public IMenuRepository Menus =>
        _menus ??= new MenuRepository(_context);

    public IRoleMenuPermissionRepository RoleMenuPermissions =>
        _roleMenuPermissions ??= new RoleMenuPermissionRepository(_context);

    public IBranchRepository Branches =>
        _branches ??= new BranchRepository(_context);

    public IMenuItemCategoryRepository MenuItemCategories =>
        _menuItemCategories ??= new MenuItemCategoryRepository(_context);

    public IMenuItemRepository MenuItems =>
        _menuItems ??= new MenuItemRepository(_context);

    public IAddonRepository Addons =>
        _addons ??= new AddonRepository(_context);

    public ITableRepository Tables =>
        _tables ??= new TableRepository(_context);

    public IReservationRepository Reservations =>
        _reservations ??= new ReservationRepository(_context);

    public IOrderRepository Orders =>
        _orders ??= new OrderRepository(_context);

    public ICustomerRepository Customers =>
        _customers ??= new CustomerRepository(_context);

    public IMembershipLevelRepository MembershipLevels =>
        _membershipLevels ??= new MembershipLevelRepository(_context);

    public ICouponRepository Coupons =>
        _coupons ??= new CouponRepository(_context);

    public IRawMaterialRepository RawMaterials =>
        _rawMaterials ??= new RawMaterialRepository(_context);

    public ISupplierRepository Suppliers =>
        _suppliers ??= new SupplierRepository(_context);

    public IPurchaseOrderRepository PurchaseOrders =>
        _purchaseOrders ??= new PurchaseOrderRepository(_context);

    public IRecipeRepository Recipes =>
        _recipes ??= new RecipeRepository(_context);

    public IDeliveryPersonRepository DeliveryPersons =>
        _deliveryPersons ??= new DeliveryPersonRepository(_context);

    public IDeliveryRepository Deliveries =>
        _deliveries ??= new DeliveryRepository(_context);

    public IEmployeeProfileRepository EmployeeProfiles =>
        _employeeProfiles ??= new EmployeeProfileRepository(_context);

    public IExpenseRepository Expenses =>
        _expenses ??= new ExpenseRepository(_context);

    public IStockTransferRepository StockTransfers =>
        _stockTransfers ??= new StockTransferRepository(_context);


    public IRepository<T> Repository<T>() where T : class
    {
        var type = typeof(T);

        if (!_repositories.ContainsKey(type))
        {
            _repositories[type] = new Repository<T>(_context);
        }

        return (IRepository<T>)_repositories[type];
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _transaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}