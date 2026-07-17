using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IMembershipLevelRepository : IRepository<MembershipLevel>
{
    Task<MembershipLevel?> GetByNameAsync(string name);
    Task<List<MembershipLevel>> GetAllOrderedAsync();
}
