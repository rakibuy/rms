namespace Uyteck.Core.Enums;

public enum PermissionType
{
    Create = 1,
    Read = 2,
    Update = 3,
    Delete = 4,
    Export = 5,
    Import = 6,
    Approve = 7,
    Reject = 8,
    Assign = 9,
    Custom = 99
}

public enum SessionStatus
{
    Active = 1,
    Expired = 2,
    Terminated = 3,
    Invalid = 4
}

public enum LogLevel
{
    Trace = 0,
    Debug = 1,
    Information = 2,
    Warning = 3,
    Error = 4,
    Critical = 5
}