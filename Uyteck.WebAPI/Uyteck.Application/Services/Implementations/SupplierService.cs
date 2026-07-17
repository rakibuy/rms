using AutoMapper;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Supplier;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class SupplierService : ISupplierService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<SupplierService> _logger;

    public SupplierService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<SupplierService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<SupplierDto?> GetByIdAsync(int id)
    {
        var supplier = await _unitOfWork.Suppliers.GetByIdAsync(id);
        return supplier == null ? null : _mapper.Map<SupplierDto>(supplier);
    }

    public async Task<PagedResult<SupplierDto>> GetPagedAsync(SupplierFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Suppliers.GetPagedAsync(
            filter.Search, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<SupplierDto>
        {
            Items = _mapper.Map<List<SupplierDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<SupplierDto> CreateAsync(CreateSupplierDto dto)
    {
        var supplier = _mapper.Map<Supplier>(dto);
        supplier.CreatedAt = DateTime.UtcNow;
        supplier.UpdatedAt = DateTime.UtcNow;
        supplier.IsDeleted = false;

        await _unitOfWork.Suppliers.AddAsync(supplier);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Supplier created: {CompanyName}", supplier.CompanyName);

        return _mapper.Map<SupplierDto>(supplier);
    }

    public async Task<SupplierDto> UpdateAsync(int id, CreateSupplierDto dto)
    {
        var supplier = await _unitOfWork.Suppliers.GetByIdAsync(id);
        if (supplier == null)
        {
            throw new KeyNotFoundException($"Supplier with ID {id} not found");
        }

        supplier.CompanyName   = dto.CompanyName;
        supplier.ContactPerson = dto.ContactPerson;
        supplier.Phone         = dto.Phone;
        supplier.Email         = dto.Email;
        supplier.Address       = dto.Address;
        supplier.IsActive      = dto.IsActive;
        supplier.UpdatedAt     = DateTime.UtcNow;

        await _unitOfWork.Suppliers.UpdateAsync(supplier);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Supplier updated: {Id}", id);

        return _mapper.Map<SupplierDto>(supplier);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var supplier = await _unitOfWork.Suppliers.GetByIdAsync(id);
        if (supplier == null) return false;

        supplier.IsDeleted = true;
        supplier.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Suppliers.UpdateAsync(supplier);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Supplier deleted: {Id}", id);

        return true;
    }

    public async Task<SupplierDueDto> GetDueAsync(int supplierId)
    {
        var supplier = await _unitOfWork.Suppliers.GetByIdAsync(supplierId);
        if (supplier == null)
        {
            throw new KeyNotFoundException($"Supplier with ID {supplierId} not found");
        }

        var orders = await _unitOfWork.PurchaseOrders.GetBySupplierAsync(supplierId);
        var totalDue = orders
            .Where(o => o.Status != PurchaseOrderStatus.CANCELLED.ToString())
            .Sum(o => o.TotalAmount - o.PaidAmount);

        return new SupplierDueDto
        {
            SupplierId  = supplierId,
            CompanyName = supplier.CompanyName,
            TotalDue    = totalDue
        };
    }

    public async Task<List<SupplierPurchaseHistoryItemDto>> GetPurchaseHistoryAsync(int supplierId)
    {
        var orders = await _unitOfWork.PurchaseOrders.GetBySupplierAsync(supplierId);

        return orders.Select(o => new SupplierPurchaseHistoryItemDto
        {
            PurchaseOrderId     = o.Id,
            PurchaseOrderNumber = o.PurchaseOrderNumber,
            Status              = o.Status,
            PaymentStatus       = o.PaymentStatus,
            TotalAmount         = o.TotalAmount,
            PaidAmount          = o.PaidAmount,
            OrderDate           = o.OrderDate
        }).ToList();
    }
}
