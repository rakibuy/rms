namespace Uyteck.Application.DTOs.Backup;

public class BackupFileDto
{
    public string   FileName     { get; set; } = null!;
    public long     SizeBytes    { get; set; }
    public DateTime CreatedAt    { get; set; }
    /// <summary>"pg_dump" (real custom-format Postgres dump) or "json" (EF-Core logical fallback).</summary>
    public string   BackupMethod { get; set; } = null!;
}

public class CreateBackupResultDto
{
    public bool    Success      { get; set; }
    public string? FileName     { get; set; }
    public long    SizeBytes    { get; set; }
    public string  BackupMethod { get; set; } = null!;
    public string? Message      { get; set; }
}

public class RestoreBackupDto
{
    public string  FileName          { get; set; } = null!;
    /// <summary>Must exactly equal "RESTORE" — a deliberate strong-confirmation gate so this can never
    /// be triggered by an accidental click; enforced in BackupService.RestoreAsync.</summary>
    public string  ConfirmationPhrase { get; set; } = null!;
}

public class RestoreBackupResultDto
{
    public bool    Success { get; set; }
    public string? Message { get; set; }
}
