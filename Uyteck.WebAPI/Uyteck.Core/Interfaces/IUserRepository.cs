// ============================================
// IUserRepository.cs
// ============================================
using Uyteck.Core.DTOs;
using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByUsernameOrEmailAsync(string usernameOrEmail);
    Task<IEnumerable<User>> GetUsersByRoleAsync(int roleId);
    Task<User?> GetUserWithRolesAsync(int userId);
    Task<IEnumerable<User>> GetAllUsersWithRolesAsync();
    IQueryable<User> QueryWithRoles();                       // DB-side IQueryable with roles included
    Task<IEnumerable<string>> GetUserPermissionsAsync(int userId);
    Task<bool> HasPermissionAsync(int userId, string permissionCode);
    Task<IEnumerable<MenuPermissionDetailsDto>> GetUserMenuPermissionsAsync(int userId);
}