using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Customer;

namespace Uyteck.Application.Services.Interfaces;

public interface ICustomerService
{
    Task<CustomerDto?> GetByIdAsync(int id);
    Task<PagedResult<CustomerDto>> GetPagedAsync(CustomerFilterDto filter);
    Task<List<CustomerDto>> SearchByPhoneAsync(string phone);
    Task<CustomerDto> CreateAsync(CreateCustomerDto dto);
    Task<CustomerDto> UpdateAsync(int id, CreateCustomerDto dto);
    Task<bool> DeleteAsync(int id);

    Task<List<CustomerOrderHistoryItemDto>> GetOrderHistoryAsync(int customerId);
    Task<List<CustomerFavoriteItemDto>> GetFavoriteItemsAsync(int customerId);

    Task<CustomerDto> TopUpWalletAsync(int customerId, decimal amount);
    Task<RedeemPointsResultDto> RedeemPointsAsync(int customerId, int points);
}
