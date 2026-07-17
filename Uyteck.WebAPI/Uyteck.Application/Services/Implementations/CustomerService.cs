using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Customer;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<CustomerService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<CustomerDto?> GetByIdAsync(int id)
    {
        var customer = await _unitOfWork.Customers.GetByIdWithDetailsAsync(id);
        return customer == null ? null : _mapper.Map<CustomerDto>(customer);
    }

    public async Task<PagedResult<CustomerDto>> GetPagedAsync(CustomerFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Customers.GetPagedAsync(
            filter.Search, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<CustomerDto>
        {
            Items = _mapper.Map<List<CustomerDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<CustomerDto>> SearchByPhoneAsync(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return new List<CustomerDto>();

        var db = _dbContextAccessor.GetDbContext();
        var matches = await db.Set<Customer>()
            .Include(c => c.MembershipLevel)
            .Where(c => c.IsDeleted == false && c.Phone.Contains(phone))
            .OrderBy(c => c.Name)
            .Take(20)
            .ToListAsync();

        return _mapper.Map<List<CustomerDto>>(matches);
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerDto dto)
    {
        var existingPhone = await _unitOfWork.Customers.GetByPhoneAsync(dto.Phone);
        if (existingPhone != null)
        {
            throw new InvalidOperationException("A customer with this phone number already exists");
        }

        if (dto.MembershipLevelId.HasValue)
        {
            var level = await _unitOfWork.MembershipLevels.GetByIdAsync(dto.MembershipLevelId.Value);
            if (level == null)
            {
                throw new InvalidOperationException("Selected membership level was not found");
            }
        }

        if (dto.ReferredByCustomerId.HasValue)
        {
            var referrer = await _unitOfWork.Customers.GetByIdAsync(dto.ReferredByCustomerId.Value);
            if (referrer == null)
            {
                throw new InvalidOperationException("Selected referrer customer was not found");
            }
        }

        var customer = _mapper.Map<Customer>(dto);
        customer.LoyaltyPoints = 0;
        customer.WalletBalance = 0;
        customer.CreatedAt     = DateTime.UtcNow;
        customer.UpdatedAt     = DateTime.UtcNow;
        customer.IsDeleted     = false;

        await _unitOfWork.Customers.AddAsync(customer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Customer created: {Name} ({Phone})", customer.Name, customer.Phone);

        var created = await _unitOfWork.Customers.GetByIdWithDetailsAsync(customer.Id);
        return _mapper.Map<CustomerDto>(created);
    }

    public async Task<CustomerDto> UpdateAsync(int id, CreateCustomerDto dto)
    {
        var customer = await _unitOfWork.Customers.GetByIdAsync(id);
        if (customer == null)
        {
            throw new KeyNotFoundException($"Customer with ID {id} not found");
        }

        var existingPhone = await _unitOfWork.Customers.GetByPhoneAsync(dto.Phone);
        if (existingPhone != null && existingPhone.Id != id)
        {
            throw new InvalidOperationException("A customer with this phone number already exists");
        }

        if (dto.MembershipLevelId.HasValue)
        {
            var level = await _unitOfWork.MembershipLevels.GetByIdAsync(dto.MembershipLevelId.Value);
            if (level == null)
            {
                throw new InvalidOperationException("Selected membership level was not found");
            }
        }

        if (dto.ReferredByCustomerId.HasValue)
        {
            if (dto.ReferredByCustomerId.Value == id)
            {
                throw new InvalidOperationException("A customer cannot refer themselves");
            }

            var referrer = await _unitOfWork.Customers.GetByIdAsync(dto.ReferredByCustomerId.Value);
            if (referrer == null)
            {
                throw new InvalidOperationException("Selected referrer customer was not found");
            }
        }

        customer.Name                 = dto.Name;
        customer.Phone                = dto.Phone;
        customer.Email                = dto.Email;
        customer.Address              = dto.Address;
        customer.Birthday             = dto.Birthday;
        customer.Anniversary          = dto.Anniversary;
        customer.MembershipLevelId    = dto.MembershipLevelId;
        customer.ReferredByCustomerId = dto.ReferredByCustomerId;
        customer.IsActive             = dto.IsActive;
        customer.UpdatedAt            = DateTime.UtcNow;

        await _unitOfWork.Customers.UpdateAsync(customer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Customer updated: {Id}", id);

        var updated = await _unitOfWork.Customers.GetByIdWithDetailsAsync(id);
        return _mapper.Map<CustomerDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var customer = await _unitOfWork.Customers.GetByIdAsync(id);
        if (customer == null) return false;

        customer.IsDeleted = true;
        customer.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Customers.UpdateAsync(customer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Customer deleted: {Id}", id);

        return true;
    }

    public async Task<List<CustomerOrderHistoryItemDto>> GetOrderHistoryAsync(int customerId)
    {
        var db = _dbContextAccessor.GetDbContext();

        return await db.Set<Order>()
            .Where(o => o.CustomerId == customerId && o.IsDeleted == false)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new CustomerOrderHistoryItemDto
            {
                OrderId       = o.Id,
                OrderNumber   = o.OrderNumber,
                Status        = o.Status,
                PaymentStatus = o.PaymentStatus,
                TotalAmount   = o.TotalAmount,
                CreatedAt     = o.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<List<CustomerFavoriteItemDto>> GetFavoriteItemsAsync(int customerId)
    {
        var db = _dbContextAccessor.GetDbContext();

        var favorites = await db.Set<OrderItem>()
            .Where(oi => oi.Order.CustomerId == customerId && oi.Order.IsDeleted == false)
            .GroupBy(oi => new { oi.MenuItemId, oi.MenuItemNameSnapshot })
            .Select(g => new CustomerFavoriteItemDto
            {
                MenuItemId    = g.Key.MenuItemId,
                MenuItemName  = g.Key.MenuItemNameSnapshot,
                TimesOrdered  = g.Count(),
                TotalQuantity = g.Sum(oi => oi.Quantity)
            })
            .OrderByDescending(f => f.TotalQuantity)
            .Take(5)
            .ToListAsync();

        return favorites;
    }

    public async Task<CustomerDto> TopUpWalletAsync(int customerId, decimal amount)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Top-up amount must be greater than zero");
        }

        var customer = await _unitOfWork.Customers.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new KeyNotFoundException($"Customer with ID {customerId} not found");
        }

        customer.WalletBalance += amount;
        customer.UpdatedAt      = DateTime.UtcNow;

        await _unitOfWork.Customers.UpdateAsync(customer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Customer {CustomerId} wallet topped up by {Amount}", customerId, amount);

        var updated = await _unitOfWork.Customers.GetByIdWithDetailsAsync(customerId);
        return _mapper.Map<CustomerDto>(updated);
    }

    /// <summary>Converts points to a discount amount using the Loyalty:PointValue AppSetting (currency per point),
    /// deducts the points immediately, and returns the discount for the POS to apply. No hold/release mechanism —
    /// if the order is abandoned after this call, the points are simply lost (documented simplification).</summary>
    public async Task<RedeemPointsResultDto> RedeemPointsAsync(int customerId, int points)
    {
        if (points <= 0)
        {
            throw new InvalidOperationException("Points to redeem must be greater than zero");
        }

        var customer = await _unitOfWork.Customers.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new KeyNotFoundException($"Customer with ID {customerId} not found");
        }

        if (customer.LoyaltyPoints < points)
        {
            throw new InvalidOperationException("Customer does not have enough loyalty points");
        }

        var db = _dbContextAccessor.GetDbContext();
        var pointValueSetting = await db.Set<AppSetting>()
            .Where(s => s.Category == "Loyalty" && s.SettingKey == "Loyalty:PointValue" && s.IsDeleted == false)
            .Select(s => s.SettingValue)
            .FirstOrDefaultAsync();

        var pointValue = decimal.TryParse(pointValueSetting, out var pv) ? pv : 0.01m;
        var discountAmount = Math.Round(points * pointValue, 2);

        customer.LoyaltyPoints -= points;
        customer.UpdatedAt      = DateTime.UtcNow;

        await _unitOfWork.Customers.UpdateAsync(customer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Customer {CustomerId} redeemed {Points} points for {Discount}", customerId, points, discountAmount);

        return new RedeemPointsResultDto
        {
            Success         = true,
            Message         = $"Redeemed {points} points for a discount of {discountAmount:0.00}",
            DiscountAmount  = discountAmount,
            RemainingPoints = customer.LoyaltyPoints
        };
    }
}
