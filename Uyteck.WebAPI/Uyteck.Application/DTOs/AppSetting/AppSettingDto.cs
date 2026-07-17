namespace Uyteck.Application.DTOs.AppSetting;

public class AppSettingDto
{
    public int     Id           { get; set; }
    public string  SettingKey   { get; set; } = null!;
    public string? SettingValue { get; set; }
    public string? Description  { get; set; }
    public string? Category     { get; set; }
    public bool    IsEncrypted  { get; set; }
    public bool    IsReadonly   { get; set; }
    public DateTime  CreatedAt  { get; set; }
    public DateTime? UpdatedAt  { get; set; }
    public int?    UpdatedBy    { get; set; }
}

public class UpsertAppSettingDto
{
    public string  SettingKey   { get; set; } = null!;
    public string? SettingValue { get; set; }
    public string? Description  { get; set; }
    public string? Category     { get; set; }
    public bool    IsEncrypted  { get; set; }
    public bool    IsReadonly   { get; set; }
}

public class AppSettingFilterDto
{
    public string? Search   { get; set; }
    public string? Category { get; set; }
    public int  Page     { get; set; } = 1;
    public int  PageSize { get; set; } = 20;
}
