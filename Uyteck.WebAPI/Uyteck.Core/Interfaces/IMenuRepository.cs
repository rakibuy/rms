using Uyteck.Core.Entities;


namespace Uyteck.Core.Interfaces;

public interface IMenuRepository : IRepository<Menu>
{
    Task<IEnumerable<Menu>> GetMenuHierarchyAsync();
    Task<IEnumerable<Menu>> GetMenusByParentIdAsync(int? parentId);
    Task<IEnumerable<Menu>> GetUserAuthorizedMenusAsync(int userId);
    Task<IEnumerable<Menu>> GetMenusByLevelAsync(int level);
    Task<int> GetMaxLevelAsync();
    Task<(IEnumerable<Menu> Items, int TotalCount)> GetPagedAsync(int pageNumber = 1, int pageSize = 10);
}