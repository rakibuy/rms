using Uyteck.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Uyteck.Infrastructure.Data;

public class DbContextAccessor : IDbContextAccessor
{
    private readonly ApplicationDbContext _context;

    public DbContextAccessor(ApplicationDbContext context)
    {
        _context = context;
    }

    public DbContext GetDbContext() => _context;
    public IModel GetModel() => _context.Model;
}
