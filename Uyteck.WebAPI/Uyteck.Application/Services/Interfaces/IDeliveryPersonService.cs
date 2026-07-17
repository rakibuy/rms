using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.DeliveryPerson;

namespace Uyteck.Application.Services.Interfaces;

public interface IDeliveryPersonService
{
    Task<DeliveryPersonDto?> GetByIdAsync(int id);
    Task<PagedResult<DeliveryPersonDto>> GetPagedAsync(DeliveryPersonFilterDto filter);
    Task<DeliveryPersonDto> CreateAsync(CreateDeliveryPersonDto dto);
    Task<DeliveryPersonDto> UpdateAsync(int id, CreateDeliveryPersonDto dto);
    Task<bool> DeleteAsync(int id);

    /// <summary>Delivery persons available for assignment (CurrentStatus = AVAILABLE, IsActive) at a branch.</summary>
    Task<List<DeliveryPersonDto>> GetAvailableAsync(int branchId);
}
