using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Uyteck.Infrastructure.Data;

/// <summary>
/// Design-time factory used by EF Core tooling (dotnet ef migrations, dotnet ef database update).
/// Provides a configured ApplicationDbContext so migration scaffolding works correctly.
/// </summary>
public class ApplicationDbContextDesignTimeFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        const string fallbackConnectionString =
            "Host=localhost;Port=5432;Database=UyteckRmsDb;Username=postgres;Password=Pass@123;SSLMode=Disable;Trust Server Certificate=true;";

        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseNpgsql(fallbackConnectionString);

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}
