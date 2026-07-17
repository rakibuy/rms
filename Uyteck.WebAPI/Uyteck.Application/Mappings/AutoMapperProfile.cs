// ============================================
// AutoMapperProfile.cs
// ============================================
using AutoMapper;
using Uyteck.Application.DTOs.Auth;
using Uyteck.Application.DTOs.Branch;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Menu;
using Uyteck.Application.DTOs.Role;
using Uyteck.Application.DTOs.User;
using Uyteck.Application.DTOs.MenuItemCategory;
using Uyteck.Application.DTOs.MenuItem;
using Uyteck.Application.DTOs.Addon;
using Uyteck.Application.DTOs.Table;
using Uyteck.Application.DTOs.Reservation;
using Uyteck.Application.DTOs.Order;
using Uyteck.Application.DTOs.Customer;
using Uyteck.Application.DTOs.MembershipLevel;
using Uyteck.Application.DTOs.Coupon;
using Uyteck.Application.DTOs.RawMaterial;
using Uyteck.Application.DTOs.Supplier;
using Uyteck.Application.DTOs.PurchaseOrder;
using Uyteck.Application.DTOs.PurchaseReturn;
using Uyteck.Application.DTOs.Recipe;
using Uyteck.Application.DTOs.DeliveryPerson;
using Uyteck.Application.DTOs.Delivery;
using Uyteck.Application.DTOs.EmployeeProfile;
using Uyteck.Application.DTOs.Shift;
using Uyteck.Application.DTOs.Attendance;
using Uyteck.Application.DTOs.LeaveRequest;
using Uyteck.Application.DTOs.Payroll;
using Uyteck.Application.DTOs.ExpenseCategory;
using Uyteck.Application.DTOs.Expense;
using Uyteck.Application.DTOs.TaxRule;
using Uyteck.Application.DTOs.JournalEntry;
using Uyteck.Application.DTOs.StockTransfer;
using Uyteck.Application.DTOs.Printer;
using Uyteck.Application.DTOs.PrintJob;
using Uyteck.Application.DTOs.IpRestriction;
using Uyteck.Core.Entities;

namespace Uyteck.Application.Mappings;

public class AutoMapperProfile : Profile
{
    public AutoMapperProfile()
    {
        // User Mappings
        CreateMap<User, UserDto>()
            .ForMember(dest => dest.Roles,
                opt => opt.MapFrom(src => src.UserRoleUsers.Select(ur => ur.Role.Name).ToList()));

        CreateMap<CreateUserDto, User>()
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
            .ForMember(dest => dest.UserRoleUsers, opt => opt.Ignore());

        CreateMap<RegisterRequestDto, User>()
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore());

        // Role Mappings
        CreateMap<Role, RoleDto>()
            .ForMember(dest => dest.Permissions,
                opt => opt.MapFrom(src => src.RoleMenuPermissions
                    .Where(rmp => rmp.IsDeleted == false)
                    .Select(rmp => rmp.PermissionType.ToString())
                    .Distinct()
                    .ToList()));

        CreateMap<CreateRoleDto, Role>()
            .ForMember(dest => dest.RoleMenuPermissions, opt => opt.Ignore())
            .ForMember(dest => dest.HierarchyLevel, opt => opt.Ignore());

        // Menu Mappings
        CreateMap<Menu, MenuDto>()
            .ForMember(dest => dest.SubMenus,     opt => opt.MapFrom(src => src.InverseParentMenu))
            .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category != null ? src.Category.Name : null));

        CreateMap<CreateMenuDto, Menu>()
            .ForMember(dest => dest.Level, opt => opt.Ignore());

        // MenuCategory Mappings
        CreateMap<MenuCategory, MenuCategoryDto>()
            .ForMember(dest => dest.MenuCount, opt => opt.Ignore());

        // AuditLog Mappings
        CreateMap<AuditLog, AuditLogDto>();

        // Branch Mappings
        CreateMap<Branch, BranchDto>()
            .ForMember(dest => dest.ManagerName,
                opt => opt.MapFrom(src => src.ManagerUser != null
                    ? (src.ManagerUser.FirstName + " " + src.ManagerUser.LastName).Trim()
                    : null));

        CreateMap<CreateBranchDto, Branch>()
            .ForMember(dest => dest.ManagerUser, opt => opt.Ignore());

        // MenuItemCategory Mappings
        CreateMap<Core.Entities.MenuItemCategory, MenuItemCategoryDto>()
            .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null));

        CreateMap<CreateMenuItemCategoryDto, Core.Entities.MenuItemCategory>()
            .ForMember(dest => dest.Branch,    opt => opt.Ignore())
            .ForMember(dest => dest.MenuItems, opt => opt.Ignore());

        // Addon Mappings
        CreateMap<Core.Entities.Addon, AddonDto>();

        CreateMap<CreateAddonDto, Core.Entities.Addon>()
            .ForMember(dest => dest.MenuItemAddons, opt => opt.Ignore());

        // MenuItemVariant Mappings
        CreateMap<MenuItemVariant, MenuItemVariantDto>();

        // MenuItem Mappings
        CreateMap<Core.Entities.MenuItem, MenuItemDto>()
            .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category != null ? src.Category.Name : null))
            .ForMember(dest => dest.BranchName,   opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null))
            .ForMember(dest => dest.Variants,     opt => opt.MapFrom(src => src.Variants.OrderBy(v => v.DisplayOrder)))
            .ForMember(dest => dest.Addons,       opt => opt.MapFrom(src => src.MenuItemAddons.Select(ma => ma.AddonId)));

        CreateMap<CreateMenuItemDto, Core.Entities.MenuItem>()
            .ForMember(dest => dest.Category,        opt => opt.Ignore())
            .ForMember(dest => dest.Branch,           opt => opt.Ignore())
            .ForMember(dest => dest.Variants,         opt => opt.Ignore())
            .ForMember(dest => dest.MenuItemAddons,   opt => opt.Ignore());

        // RestaurantTable Mappings
        CreateMap<RestaurantTable, TableDto>()
            .ForMember(dest => dest.BranchName,            opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null))
            .ForMember(dest => dest.MergedIntoTableNumber,  opt => opt.MapFrom(src => src.MergedIntoTable != null ? src.MergedIntoTable.TableNumber : null));

        CreateMap<CreateTableDto, RestaurantTable>()
            .ForMember(dest => dest.Branch,           opt => opt.Ignore())
            .ForMember(dest => dest.MergedIntoTable,  opt => opt.Ignore())
            .ForMember(dest => dest.MergedFromTables, opt => opt.Ignore())
            .ForMember(dest => dest.Reservations,     opt => opt.Ignore())
            .ForMember(dest => dest.MergedIntoTableId, opt => opt.Ignore());

        // Reservation Mappings
        CreateMap<Core.Entities.Reservation, ReservationDto>()
            .ForMember(dest => dest.BranchName,  opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null))
            .ForMember(dest => dest.TableNumber, opt => opt.MapFrom(src => src.Table != null ? src.Table.TableNumber : null));

        CreateMap<CreateReservationDto, Core.Entities.Reservation>()
            .ForMember(dest => dest.Branch, opt => opt.Ignore())
            .ForMember(dest => dest.Table,  opt => opt.Ignore());

        // Order Mappings (entity → DTO only; creation is hand-built in OrderService because
        // items/addons are server-recomputed, never trusted from the client).
        CreateMap<Core.Entities.Order, OrderDto>()
            .ForMember(dest => dest.BranchName,        opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null))
            .ForMember(dest => dest.TableNumber,       opt => opt.MapFrom(src => src.Table != null ? src.Table.TableNumber : null))
            .ForMember(dest => dest.CreatedByUserName, opt => opt.MapFrom(src => src.CreatedByUser != null ? src.CreatedByUser.Username : null))
            .ForMember(dest => dest.CustomerDisplayName, opt => opt.MapFrom(src => src.Customer != null ? src.Customer.Name : src.CustomerName))
            .ForMember(dest => dest.Items,             opt => opt.MapFrom(src => src.OrderItems));

        CreateMap<Core.Entities.OrderItem, OrderItemDto>()
            .ForMember(dest => dest.MenuItemVariantName, opt => opt.MapFrom(src => src.MenuItemVariant != null ? src.MenuItemVariant.Name : null))
            .ForMember(dest => dest.Addons,              opt => opt.MapFrom(src => src.OrderItemAddons));

        CreateMap<Core.Entities.OrderItemAddon, OrderItemAddonDto>();

        // MembershipLevel Mappings
        CreateMap<Core.Entities.MembershipLevel, MembershipLevelDto>();
        CreateMap<CreateMembershipLevelDto, Core.Entities.MembershipLevel>();

        // Customer Mappings
        CreateMap<Core.Entities.Customer, CustomerDto>()
            .ForMember(dest => dest.MembershipLevelName,
                opt => opt.MapFrom(src => src.MembershipLevel != null ? src.MembershipLevel.Name : null))
            .ForMember(dest => dest.ReferredByCustomerName,
                opt => opt.MapFrom(src => src.ReferredByCustomer != null ? src.ReferredByCustomer.Name : null));

        CreateMap<CreateCustomerDto, Core.Entities.Customer>()
            .ForMember(dest => dest.MembershipLevel,     opt => opt.Ignore())
            .ForMember(dest => dest.ReferredByCustomer,  opt => opt.Ignore());

        // Coupon Mappings
        CreateMap<Core.Entities.Coupon, CouponDto>()
            .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null));

        CreateMap<CreateCouponDto, Core.Entities.Coupon>()
            .ForMember(dest => dest.Branch, opt => opt.Ignore());

        // RawMaterial Mappings
        CreateMap<Core.Entities.RawMaterial, RawMaterialDto>()
            .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null))
            .ForMember(dest => dest.IsLowStock, opt => opt.MapFrom(src => src.CurrentStock <= src.ReorderLevel));

        CreateMap<CreateRawMaterialDto, Core.Entities.RawMaterial>()
            .ForMember(dest => dest.Branch, opt => opt.Ignore())
            .ForMember(dest => dest.CurrentStock, opt => opt.Ignore())
            .ForMember(dest => dest.CostPerUnit, opt => opt.Ignore());

        // Supplier Mappings
        CreateMap<Core.Entities.Supplier, SupplierDto>();
        CreateMap<CreateSupplierDto, Core.Entities.Supplier>();

        // PurchaseOrder Mappings
        CreateMap<Core.Entities.PurchaseOrder, PurchaseOrderDto>()
            .ForMember(dest => dest.SupplierName, opt => opt.MapFrom(src => src.Supplier != null ? src.Supplier.CompanyName : null))
            .ForMember(dest => dest.BranchName,   opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null))
            .ForMember(dest => dest.Items,        opt => opt.MapFrom(src => src.Items));

        CreateMap<Core.Entities.PurchaseOrderItem, PurchaseOrderItemDto>()
            .ForMember(dest => dest.RawMaterialName, opt => opt.MapFrom(src => src.RawMaterial != null ? src.RawMaterial.Name : null))
            .ForMember(dest => dest.Unit,             opt => opt.MapFrom(src => src.RawMaterial != null ? src.RawMaterial.Unit : null));

        // PurchaseReturn Mappings
        CreateMap<Core.Entities.PurchaseReturn, PurchaseReturnDto>()
            .ForMember(dest => dest.PurchaseOrderNumber, opt => opt.MapFrom(src => src.PurchaseOrder != null ? src.PurchaseOrder.PurchaseOrderNumber : null))
            .ForMember(dest => dest.RawMaterialName,     opt => opt.MapFrom(src => src.RawMaterial != null ? src.RawMaterial.Name : null));

        // Recipe Mappings
        CreateMap<Core.Entities.Recipe, RecipeDto>()
            .ForMember(dest => dest.MenuItemName,  opt => opt.MapFrom(src => src.MenuItem != null ? src.MenuItem.Name : null))
            .ForMember(dest => dest.MenuItemPrice, opt => opt.MapFrom(src => src.MenuItem != null ? src.MenuItem.Price : 0))
            .ForMember(dest => dest.Ingredients,   opt => opt.MapFrom(src => src.Ingredients));

        CreateMap<Core.Entities.RecipeIngredient, RecipeIngredientDto>()
            .ForMember(dest => dest.RawMaterialName, opt => opt.MapFrom(src => src.RawMaterial != null ? src.RawMaterial.Name : null))
            .ForMember(dest => dest.Unit,             opt => opt.MapFrom(src => src.RawMaterial != null ? src.RawMaterial.Unit : null))
            .ForMember(dest => dest.CostPerUnit,      opt => opt.MapFrom(src => src.RawMaterial != null ? src.RawMaterial.CostPerUnit : 0));

        // DeliveryPerson Mappings
        CreateMap<Core.Entities.DeliveryPerson, DeliveryPersonDto>()
            .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null));

        CreateMap<CreateDeliveryPersonDto, Core.Entities.DeliveryPerson>()
            .ForMember(dest => dest.Branch, opt => opt.Ignore())
            .ForMember(dest => dest.CurrentStatus, opt => opt.Ignore());

        // Delivery Mappings
        CreateMap<Core.Entities.Delivery, DeliveryDto>()
            .ForMember(dest => dest.OrderNumber,         opt => opt.MapFrom(src => src.Order != null ? src.Order.OrderNumber : null))
            .ForMember(dest => dest.DeliveryPersonName,  opt => opt.MapFrom(src => src.DeliveryPerson != null ? src.DeliveryPerson.Name : null))
            .ForMember(dest => dest.DeliveryPersonPhone, opt => opt.MapFrom(src => src.DeliveryPerson != null ? src.DeliveryPerson.Phone : null));

        // EmployeeProfile Mappings
        CreateMap<Core.Entities.EmployeeProfile, EmployeeProfileDto>()
            .ForMember(dest => dest.UserFullName, opt => opt.MapFrom(src => src.User != null
                ? (($"{src.User.FirstName} {src.User.LastName}").Trim() != "" ? $"{src.User.FirstName} {src.User.LastName}".Trim() : src.User.Username)
                : null))
            .ForMember(dest => dest.Username,   opt => opt.MapFrom(src => src.User != null ? src.User.Username : null))
            .ForMember(dest => dest.Email,      opt => opt.MapFrom(src => src.User != null ? src.User.Email : null))
            .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null));

        // Shift Mappings
        CreateMap<Core.Entities.Shift, ShiftDto>()
            .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null));

        CreateMap<Core.Entities.ShiftAssignment, ShiftAssignmentDto>()
            .ForMember(dest => dest.EmployeeName,  opt => opt.MapFrom(src => src.EmployeeProfile != null && src.EmployeeProfile.User != null
                ? (($"{src.EmployeeProfile.User.FirstName} {src.EmployeeProfile.User.LastName}").Trim() != "" ? $"{src.EmployeeProfile.User.FirstName} {src.EmployeeProfile.User.LastName}".Trim() : src.EmployeeProfile.User.Username)
                : null))
            .ForMember(dest => dest.EmployeeCode,   opt => opt.MapFrom(src => src.EmployeeProfile != null ? src.EmployeeProfile.EmployeeCode : null))
            .ForMember(dest => dest.ShiftName,      opt => opt.MapFrom(src => src.Shift != null ? src.Shift.Name : null))
            .ForMember(dest => dest.ShiftStartTime, opt => opt.MapFrom(src => src.Shift != null ? src.Shift.StartTime : (TimeSpan?)null))
            .ForMember(dest => dest.ShiftEndTime,   opt => opt.MapFrom(src => src.Shift != null ? src.Shift.EndTime : (TimeSpan?)null));

        // Attendance Mappings
        CreateMap<Core.Entities.Attendance, AttendanceDto>()
            .ForMember(dest => dest.EmployeeName, opt => opt.MapFrom(src => src.EmployeeProfile != null && src.EmployeeProfile.User != null
                ? (($"{src.EmployeeProfile.User.FirstName} {src.EmployeeProfile.User.LastName}").Trim() != "" ? $"{src.EmployeeProfile.User.FirstName} {src.EmployeeProfile.User.LastName}".Trim() : src.EmployeeProfile.User.Username)
                : null))
            .ForMember(dest => dest.EmployeeCode, opt => opt.MapFrom(src => src.EmployeeProfile != null ? src.EmployeeProfile.EmployeeCode : null));

        // LeaveRequest Mappings
        CreateMap<Core.Entities.LeaveRequest, LeaveRequestDto>()
            .ForMember(dest => dest.EmployeeName, opt => opt.MapFrom(src => src.EmployeeProfile != null && src.EmployeeProfile.User != null
                ? (($"{src.EmployeeProfile.User.FirstName} {src.EmployeeProfile.User.LastName}").Trim() != "" ? $"{src.EmployeeProfile.User.FirstName} {src.EmployeeProfile.User.LastName}".Trim() : src.EmployeeProfile.User.Username)
                : null))
            .ForMember(dest => dest.EmployeeCode,   opt => opt.MapFrom(src => src.EmployeeProfile != null ? src.EmployeeProfile.EmployeeCode : null))
            .ForMember(dest => dest.ApprovedByName, opt => opt.MapFrom(src => src.ApprovedByUser != null
                ? (($"{src.ApprovedByUser.FirstName} {src.ApprovedByUser.LastName}").Trim() != "" ? $"{src.ApprovedByUser.FirstName} {src.ApprovedByUser.LastName}".Trim() : src.ApprovedByUser.Username)
                : null));

        // Payroll Mappings
        CreateMap<Core.Entities.Payroll, PayrollDto>()
            .ForMember(dest => dest.EmployeeName, opt => opt.MapFrom(src => src.EmployeeProfile != null && src.EmployeeProfile.User != null
                ? (($"{src.EmployeeProfile.User.FirstName} {src.EmployeeProfile.User.LastName}").Trim() != "" ? $"{src.EmployeeProfile.User.FirstName} {src.EmployeeProfile.User.LastName}".Trim() : src.EmployeeProfile.User.Username)
                : null))
            .ForMember(dest => dest.EmployeeCode, opt => opt.MapFrom(src => src.EmployeeProfile != null ? src.EmployeeProfile.EmployeeCode : null));

        // ExpenseCategory Mappings
        CreateMap<Core.Entities.ExpenseCategory, ExpenseCategoryDto>();
        CreateMap<CreateExpenseCategoryDto, Core.Entities.ExpenseCategory>();

        // Expense Mappings
        CreateMap<Core.Entities.Expense, ExpenseDto>()
            .ForMember(dest => dest.ExpenseCategoryName, opt => opt.MapFrom(src => src.ExpenseCategory != null ? src.ExpenseCategory.Name : null))
            .ForMember(dest => dest.BranchName,          opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null))
            .ForMember(dest => dest.ApprovedByName,       opt => opt.MapFrom(src => src.ApprovedByUser != null
                ? (($"{src.ApprovedByUser.FirstName} {src.ApprovedByUser.LastName}").Trim() != "" ? $"{src.ApprovedByUser.FirstName} {src.ApprovedByUser.LastName}".Trim() : src.ApprovedByUser.Username)
                : null))
            .ForMember(dest => dest.CreatedByName, opt => opt.MapFrom(src => src.CreatedByUser != null
                ? (($"{src.CreatedByUser.FirstName} {src.CreatedByUser.LastName}").Trim() != "" ? $"{src.CreatedByUser.FirstName} {src.CreatedByUser.LastName}".Trim() : src.CreatedByUser.Username)
                : null));

        // TaxRule Mappings
        CreateMap<Core.Entities.TaxRule, TaxRuleDto>()
            .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null));

        // JournalEntry Mappings
        CreateMap<Core.Entities.JournalEntry, JournalEntryDto>()
            .ForMember(dest => dest.CreatedByName, opt => opt.MapFrom(src => src.CreatedByUser != null
                ? (($"{src.CreatedByUser.FirstName} {src.CreatedByUser.LastName}").Trim() != "" ? $"{src.CreatedByUser.FirstName} {src.CreatedByUser.LastName}".Trim() : src.CreatedByUser.Username)
                : null));

        // StockTransfer Mappings
        CreateMap<Core.Entities.StockTransfer, StockTransferDto>()
            .ForMember(dest => dest.FromBranchName,      opt => opt.MapFrom(src => src.FromBranch != null ? src.FromBranch.Name : null))
            .ForMember(dest => dest.ToBranchName,        opt => opt.MapFrom(src => src.ToBranch != null ? src.ToBranch.Name : null))
            .ForMember(dest => dest.RawMaterialName,     opt => opt.MapFrom(src => src.FromRawMaterial != null ? src.FromRawMaterial.Name : null))
            .ForMember(dest => dest.Unit,                opt => opt.MapFrom(src => src.FromRawMaterial != null ? src.FromRawMaterial.Unit : null))
            .ForMember(dest => dest.RequestedByUserName, opt => opt.MapFrom(src => src.RequestedByUser != null ? src.RequestedByUser.Username : null))
            .ForMember(dest => dest.ApprovedByUserName,  opt => opt.MapFrom(src => src.ApprovedByUser != null ? src.ApprovedByUser.Username : null));

        // Printer Mappings
        CreateMap<Core.Entities.Printer, PrinterDto>()
            .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : null));

        // PrintJob Mappings (audit/queue record — no real hardware transmission, see PrintJobService)
        CreateMap<Core.Entities.PrintJob, PrintJobDto>()
            .ForMember(dest => dest.PrinterName, opt => opt.MapFrom(src => src.Printer != null ? src.Printer.Name : null));

        // IpRestrictionRule Mappings (Phase 13)
        CreateMap<Core.Entities.IpRestrictionRule, IpRestrictionRuleDto>();
    }
}