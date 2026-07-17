using Microsoft.Extensions.Logging;

namespace Uyteck.Core.Enums;

public enum StoredProcedures
{
    // User Related
    SP_GetUsersByRole,
    SP_GetAllUserPermissions,
    SP_GetUserWithRoles,
    SP_CheckUserPermission,
    SP_GetUserMenuPermissions,

    // Role Related
    SP_GetRoleHierarchy,
    SP_GetRolePermissions,
    SP_AssignPermissionsToRole,

    // Menu Related
    SP_GetUserAuthorizedMenus,
    SP_GetMenuHierarchy,
    SP_GetMenusByLevel,

    // Permission Related
    SP_BulkAssignPermissions,

    // Reporting
    SP_GetUserActivityReport,
    SP_GetPermissionUsageReport,
    SP_GetRoleAssignmentReport,
    SP_GetSystemHealthMetrics,

    // Vector Search
    SP_SearchSimilarVectors,
    SP_GetVectorsByEntity,

    // Performance Analytics
    SP_GetPerformanceMetrics,
    SP_GetApiEndpointStatistics,
    SP_GetErrorLogs,
    SP_GetWarningLogs
}

public static class StoredProcedureExtensions
{
    private static readonly Dictionary<StoredProcedures, string> _procedureNames = new()
    {
        { StoredProcedures.SP_GetUsersByRole, "sp_get_users_by_role" },
        { StoredProcedures.SP_GetAllUserPermissions, "sp_get_all_user_permissions" },
        { StoredProcedures.SP_GetUserWithRoles, "sp_get_user_with_roles" },
        { StoredProcedures.SP_CheckUserPermission, "sp_check_user_permission" },
        { StoredProcedures.SP_GetUserMenuPermissions, "sp_get_user_menu_permissions" },
        { StoredProcedures.SP_GetRoleHierarchy, "sp_get_role_hierarchy" },
        { StoredProcedures.SP_GetRolePermissions, "sp_get_role_permissions" },
        { StoredProcedures.SP_AssignPermissionsToRole, "sp_assign_permissions_to_role" },
        { StoredProcedures.SP_GetUserAuthorizedMenus, "sp_get_user_authorized_menus" },
        { StoredProcedures.SP_GetMenuHierarchy, "sp_get_menu_hierarchy" },
        { StoredProcedures.SP_GetMenusByLevel, "sp_get_menus_by_level" },
        { StoredProcedures.SP_BulkAssignPermissions, "sp_bulk_assign_permissions" },
        { StoredProcedures.SP_GetUserActivityReport, "sp_get_user_activity_report" },
        { StoredProcedures.SP_GetPermissionUsageReport, "sp_get_permission_usage_report" },
        { StoredProcedures.SP_GetRoleAssignmentReport, "sp_get_role_assignment_report" },
        { StoredProcedures.SP_GetSystemHealthMetrics, "sp_get_system_health_metrics" },
        { StoredProcedures.SP_SearchSimilarVectors, "sp_search_similar_vectors" },
        { StoredProcedures.SP_GetVectorsByEntity, "sp_get_vectors_by_entity" },
        { StoredProcedures.SP_GetPerformanceMetrics, "sp_get_performance_metrics" },
        { StoredProcedures.SP_GetApiEndpointStatistics, "sp_get_api_endpoint_statistics" },
        { StoredProcedures.SP_GetErrorLogs, "sp_get_error_logs" },
        { StoredProcedures.SP_GetWarningLogs, "sp_get_warning_logs" }
    };

    public static string GetName(this StoredProcedures sp)
    {
        return _procedureNames.TryGetValue(sp, out var name) ? name : sp.ToString();
    }

    public static void LogExecution(this StoredProcedures sp, ILogger? logger = null)
    {
        var spName = sp.GetName();
        logger?.LogInformation("Executing Stored Procedure: {StoredProcedure} at {Timestamp}",
            spName, DateTime.UtcNow);
        Console.WriteLine($"[SP_EXECUTION] {spName} - {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}");
    }
}