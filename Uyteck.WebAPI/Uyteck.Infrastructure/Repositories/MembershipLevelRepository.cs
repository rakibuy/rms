// ============================================
// MembershipLevelRepository.cs
// ============================================
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class MembershipLevelRepository : Repository<MembershipLevel>, IMembershipLevelRepository
{
    public MembershipLevelRepository(ApplicationDbContext context) : base(context) { }

    public async Task<MembershipLevel?> GetByNameAsync(string name)
    {
        return await _dbSet.FirstOrDefaultAsync(m => m.Name == name && m.IsDeleted == false);
    }

    public async Task<List<MembershipLevel>> GetAllOrderedAsync()
    {
        return await _dbSet
            .Where(m => m.IsDeleted == false)
            .OrderBy(m => m.DisplayOrder)
            .ThenBy(m => m.MinPointsRequired)
            .ToListAsync();
    }
}
