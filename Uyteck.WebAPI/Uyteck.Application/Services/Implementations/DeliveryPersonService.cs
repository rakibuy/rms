using AutoMapper;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.DeliveryPerson;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class DeliveryPersonService : IDeliveryPersonService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<DeliveryPersonService> _logger;

    public DeliveryPersonService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<DeliveryPersonService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<DeliveryPersonDto?> GetByIdAsync(int id)
    {
        var item = await _unitOfWork.DeliveryPersons.GetByIdWithBranchAsync(id);
        return item == null ? null : _mapper.Map<DeliveryPersonDto>(item);
    }

    public async Task<PagedResult<DeliveryPersonDto>> GetPagedAsync(DeliveryPersonFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.DeliveryPersons.GetPagedAsync(
            filter.Search, filter.BranchId, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<DeliveryPersonDto>
        {
            Items = _mapper.Map<List<DeliveryPersonDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<DeliveryPersonDto> CreateAsync(CreateDeliveryPersonDto dto)
    {
        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        var person = _mapper.Map<DeliveryPerson>(dto);
        person.CurrentStatus = DeliveryPersonStatus.AVAILABLE.ToString();
        person.CreatedAt     = DateTime.UtcNow;
        person.UpdatedAt     = DateTime.UtcNow;
        person.IsDeleted     = false;

        await _unitOfWork.DeliveryPersons.AddAsync(person);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Delivery person created: {Name}", person.Name);

        var created = await _unitOfWork.DeliveryPersons.GetByIdWithBranchAsync(person.Id);
        return _mapper.Map<DeliveryPersonDto>(created);
    }

    public async Task<DeliveryPersonDto> UpdateAsync(int id, CreateDeliveryPersonDto dto)
    {
        var person = await _unitOfWork.DeliveryPersons.GetByIdAsync(id);
        if (person == null)
        {
            throw new KeyNotFoundException($"Delivery person with ID {id} not found");
        }

        var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId);
        if (branch == null)
        {
            throw new InvalidOperationException("Selected branch was not found");
        }

        person.Name        = dto.Name;
        person.Phone        = dto.Phone;
        person.Email        = dto.Email;
        person.VehicleInfo  = dto.VehicleInfo;
        person.UserId        = dto.UserId;
        person.BranchId      = dto.BranchId;
        person.IsActive      = dto.IsActive;
        person.UpdatedAt     = DateTime.UtcNow;

        await _unitOfWork.DeliveryPersons.UpdateAsync(person);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Delivery person updated: {Id}", id);

        var updated = await _unitOfWork.DeliveryPersons.GetByIdWithBranchAsync(id);
        return _mapper.Map<DeliveryPersonDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var person = await _unitOfWork.DeliveryPersons.GetByIdAsync(id);
        if (person == null) return false;

        person.IsDeleted = true;
        person.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.DeliveryPersons.UpdateAsync(person);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Delivery person deleted: {Id}", id);

        return true;
    }

    public async Task<List<DeliveryPersonDto>> GetAvailableAsync(int branchId)
    {
        var items = await _unitOfWork.DeliveryPersons.GetAvailableAsync(branchId);
        return _mapper.Map<List<DeliveryPersonDto>>(items);
    }
}
