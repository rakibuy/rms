namespace Uyteck.Application.DTOs.User;

public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string? CountryCode { get; set; }
    public string? LanguageCode { get; set; }
    public List<string> Roles { get; set; } = new();
}

public class CreateUserDto
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? CountryCode { get; set; }
    public string? LanguageCode { get; set; }
    public List<int> RoleIds { get; set; } = new();
}

public class UpdateUserDto
{
    public string? Email { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public bool? IsActive { get; set; }
    public string? CountryCode { get; set; }
    public string? LanguageCode { get; set; }
    public List<int>? RoleIds { get; set; }
}

public class UserFilterDto
{
    public string? Search { get; set; }
    public List<string>? Roles { get; set; }
    public bool? IsActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SortField { get; set; }
    public int? SortOrder { get; set; } // 1 for ASC, -1 for DESC
}

public class UpdateMyProfileDto
{
    public string? FirstName    { get; set; }
    public string? LastName     { get; set; }
    public string? AvatarUrl    { get; set; }
    public string? PhoneNumber  { get; set; }
    public string? Timezone     { get; set; }
    public string? CountryCode  { get; set; }
    public string? LanguageCode { get; set; }
}