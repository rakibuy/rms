// ============================================================
// UserProfileDto.cs
// Comprehensive profile DTO — all stats in one API response
// ============================================================
namespace Uyteck.Application.DTOs.User;

// ─── Root DTO ────────────────────────────────────────────────
public class UserProfileDto
{
    // ── Basic info ──────────────────────────────────────────
    public int      Id                  { get; set; }
    public string   Username            { get; set; } = string.Empty;
    public string   Email               { get; set; } = string.Empty;
    public string?  FirstName           { get; set; }
    public string?  LastName            { get; set; }
    public string   FullName            { get; set; } = string.Empty;
    public string?  AvatarUrl           { get; set; }
    public string?  PhoneNumber         { get; set; }
    public string?  Timezone            { get; set; }
    public string?  CountryCode         { get; set; }
    public string?  LanguageCode        { get; set; }
    public bool     IsActive            { get; set; }
    public bool     IsGoogleUser        { get; set; }
    public bool     IsEmailConfirmed    { get; set; }
    public bool     IsTwoFactorEnabled  { get; set; }
    public bool     MustChangePassword  { get; set; }
    public DateTime?  CreatedAt         { get; set; }
    public DateTime?  LastLoginAt       { get; set; }
    public List<string> Roles           { get; set; } = new();

    // ── Stats sections ──────────────────────────────────────
    public VocabStatsDto          VocabStats        { get; set; } = new();
    public VerbStatsDto           VerbStats         { get; set; } = new();
    public SpecialWordStatsDto    SpecialWordStats  { get; set; } = new();
    public IeltsStatsDto          IeltsStats        { get; set; } = new();
    public DailyChallengeStatsDto DailyStats        { get; set; } = new();

    // ── Recent activity (last 10 across all types) ──────────
    public List<RecentExamItemDto> RecentExams { get; set; } = new();
}

// ─── Vocabulary Stats ─────────────────────────────────────────
public class VocabStatsDto
{
    public int TotalExamsTaken      { get; set; }
    public int TotalSectionsStarted { get; set; }
    public int TotalBookmarks       { get; set; }
    public int BestScorePct         { get; set; }
    public int AverageScorePct      { get; set; }
    public List<LevelProgressDto> LevelProgress { get; set; } = new();
}

// ─── Verb Stats ───────────────────────────────────────────────
public class VerbStatsDto
{
    public int TotalExamsTaken      { get; set; }
    public int TotalSectionsStarted { get; set; }
    public int TotalBookmarks       { get; set; }
    public int BestScorePct         { get; set; }
    public int AverageScorePct      { get; set; }
    public List<LevelProgressDto> LevelProgress { get; set; } = new();
}

// ─── Special Word Stats ───────────────────────────────────────
public class SpecialWordStatsDto
{
    public int TotalExamsTaken      { get; set; }
    public int TotalSectionsStarted { get; set; }
    public int TotalBookmarks       { get; set; }
    public int BestScorePct         { get; set; }
    public int AverageScorePct      { get; set; }
    public List<LevelProgressDto> LevelProgress { get; set; } = new();
}

// ─── IELTS Stats ──────────────────────────────────────────────
public class IeltsStatsDto
{
    public int     TotalTestsTaken    { get; set; }
    public decimal BestOverallBand    { get; set; }
    public decimal LatestListening    { get; set; }
    public decimal LatestReading      { get; set; }
    public decimal LatestWriting      { get; set; }
    public decimal LatestSpeaking     { get; set; }
    public decimal LatestOverallBand  { get; set; }
    public List<IeltsBandHistoryDto> History { get; set; } = new();
}

public class IeltsBandHistoryDto
{
    public string  YearLabel      { get; set; } = string.Empty;
    public short   TestNumber     { get; set; }
    public decimal? Listening     { get; set; }
    public decimal? Reading       { get; set; }
    public decimal? Writing       { get; set; }
    public decimal? Speaking      { get; set; }
    public decimal? OverallBand   { get; set; }
    public DateTime? ScoredAt    { get; set; }
}

// ─── Daily Challenge Stats ────────────────────────────────────
public class DailyChallengeStatsDto
{
    public int    TotalCompleted  { get; set; }
    public int    BestScorePct    { get; set; }
    public int    AverageScorePct { get; set; }
    // Streak values come from localStorage on the client —
    // server-side streak is provided here as a fallback
    public int    CurrentStreak   { get; set; }
    public int    LongestStreak   { get; set; }
    public string? LastActiveDate  { get; set; }
    public List<DailyChallengeRecordDto> Recent { get; set; } = new();
}

public class DailyChallengeRecordDto
{
    public string Date     { get; set; } = string.Empty;
    public int    Score    { get; set; }
    public int    Total    { get; set; }
    public int    ScorePct { get; set; }
}

// ─── Shared helpers ───────────────────────────────────────────
public class LevelProgressDto
{
    public string Level              { get; set; } = string.Empty;
    public int    SectionsCompleted  { get; set; }
    public int    BestScorePct       { get; set; }
}

public class RecentExamItemDto
{
    public string   Type      { get; set; } = string.Empty; // Vocab | Verb | Special | IELTS | Daily
    public string   Title     { get; set; } = string.Empty;
    public int      Score     { get; set; }
    public int      Total     { get; set; }
    public int      ScorePct  { get; set; }
    public DateTime TakenAt   { get; set; }
}
