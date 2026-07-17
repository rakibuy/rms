namespace Uyteck.Application.DTOs.Common;

// ─── Standard API wrapper ─────────────────────────────────────────────────────
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

// ─── Offset-based paging  (use for normal tables, up to ~1M rows) ─────────────
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }

    // Derived — no extra DB query needed
    public int  TotalPages      => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage     => PageNumber < TotalPages;
    public int  FirstItemIndex  => TotalCount == 0 ? 0 : (PageNumber - 1) * PageSize + 1;
    public int  LastItemIndex   => Math.Min(PageNumber * PageSize, TotalCount);
}

// ─── Cursor-based paging  (use for 1M+ rows / infinite scroll) ───────────────
// Much faster than OFFSET at high page numbers because it uses WHERE id > cursor.
// Frontend stores NextCursor and passes it on the next request.
public class CursorPagedResult<T, TKey>
    where TKey : struct
{
    public List<T> Items       { get; set; } = new();
    public int     PageSize    { get; set; }
    public bool    HasNextPage { get; set; }
    public TKey?   NextCursor  { get; set; }   // pass this as afterCursor on next call
}

// ─── Audit log DTO (used by AuditLogService) ─────────────────────────────────
public class AuditLogDto
{
    public int     Id        { get; set; }
    public int?    UserId    { get; set; }
    public string? UserName  { get; set; }   // populated by the service JOIN
    public string  Action    { get; set; } = string.Empty;
    public string  TableName { get; set; } = string.Empty;
    public int?    RecordId  { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class AuditLogFilterDto
{
    public int?    UserId    { get; set; }
    public string? Search    { get; set; }   // searches action + tableName + username
    public string? Action    { get; set; }
    public string? TableName { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate   { get; set; }
    public int  Page     { get; set; } = 1;
    public int  PageSize { get; set; } = 20;
}
