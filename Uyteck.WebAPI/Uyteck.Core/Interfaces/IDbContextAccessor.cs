using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Uyteck.Core.Interfaces;

public interface IDbContextAccessor
{
    DbContext GetDbContext();
    IModel GetModel();
}
