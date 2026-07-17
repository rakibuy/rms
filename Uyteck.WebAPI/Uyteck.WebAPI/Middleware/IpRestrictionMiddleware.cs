// ============================================
// IpRestrictionMiddleware.cs
// ============================================
using System.Net;
using System.Text.Json;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;

namespace Uyteck.WebAPI.Middleware;

/// <summary>
/// Checks the caller's IP against active IpRestrictionRule rows:
///   - if any active BLOCK rule matches → 403
///   - if any active ALLOW rule exists and none match the caller → 403
///   - otherwise → pass through
///
/// OFF BY DEFAULT: with zero active rules (the out-of-the-box state) this middleware is a no-op, so it
/// can never accidentally lock out this dev environment. localhost/127.0.0.1/::1 are also never blocked
/// even if a rule somehow matched them (defense in depth on top of the create/update-time guard in
/// IpRestrictionRuleService).
///
/// Respects X-Forwarded-For (first entry) when present, same idea as any reverse-proxy-aware app —
/// falls back to HttpContext.Connection.RemoteIpAddress otherwise. Mirrors GlobalExceptionMiddleware's
/// constructor-injected-per-request style (IIpRestrictionRuleService is Scoped, so it's resolved via
/// InvokeAsync parameters rather than the constructor).
/// </summary>
public class IpRestrictionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IpRestrictionMiddleware> _logger;

    private static readonly HashSet<string> NeverBlock = new(StringComparer.OrdinalIgnoreCase)
    {
        "127.0.0.1", "::1", "localhost", "0.0.0.0", "::"
    };

    public IpRestrictionMiddleware(RequestDelegate next, ILogger<IpRestrictionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IIpRestrictionRuleService ruleService)
    {
        var rules = await ruleService.GetActiveRulesAsync();

        // Off by default — zero active rules means this middleware never enforces anything.
        if (rules.Count == 0)
        {
            await _next(context);
            return;
        }

        var callerIp = ResolveCallerIp(context);

        // Safety net: never block the loopback address, no matter what rules say.
        if (!NeverBlock.Contains(callerIp))
        {
            var blockRules = rules.Where(r => !r.IsAllowed).ToList();
            var allowRules = rules.Where(r => r.IsAllowed).ToList();

            if (blockRules.Any(r => Matches(callerIp, r.IpAddressOrCidr)))
            {
                _logger.LogWarning("Blocked request from {Ip} — matched a block rule", callerIp);
                await WriteForbiddenAsync(context, "Access denied: your IP address is blocked.");
                return;
            }

            if (allowRules.Count > 0 && !allowRules.Any(r => Matches(callerIp, r.IpAddressOrCidr)))
            {
                _logger.LogWarning("Blocked request from {Ip} — allow-list is active and IP did not match", callerIp);
                await WriteForbiddenAsync(context, "Access denied: your IP address is not on the allow-list.");
                return;
            }
        }

        await _next(context);
    }

    private static string ResolveCallerIp(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            // X-Forwarded-For can be a comma-separated chain "client, proxy1, proxy2" — first entry is the client.
            var first = forwarded.Split(',')[0].Trim();
            if (!string.IsNullOrWhiteSpace(first))
                return first;
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    /// <summary>Matches an exact IP or a CIDR block (e.g. "203.0.113.0/24"). Falls back to a literal
    /// string comparison if the rule value or caller IP fails to parse as an IPAddress.</summary>
    internal static bool Matches(string callerIp, string ruleIpOrCidr)
    {
        ruleIpOrCidr = ruleIpOrCidr.Trim();

        if (!ruleIpOrCidr.Contains('/'))
        {
            return string.Equals(callerIp, ruleIpOrCidr, StringComparison.OrdinalIgnoreCase);
        }

        var parts = ruleIpOrCidr.Split('/');
        if (parts.Length != 2
            || !IPAddress.TryParse(parts[0], out var ruleAddress)
            || !int.TryParse(parts[1], out var prefixLength)
            || !IPAddress.TryParse(callerIp, out var callerAddress))
        {
            return false;
        }

        // IPv4-mapped IPv6 addresses (::ffff:x.x.x.x) — normalize so a plain IPv4 rule still matches.
        if (callerAddress.IsIPv4MappedToIPv6) callerAddress = callerAddress.MapToIPv4();
        if (ruleAddress.IsIPv4MappedToIPv6) ruleAddress = ruleAddress.MapToIPv4();

        if (ruleAddress.AddressFamily != callerAddress.AddressFamily) return false;

        var ruleBytes = ruleAddress.GetAddressBytes();
        var callerBytes = callerAddress.GetAddressBytes();

        if (prefixLength < 0 || prefixLength > ruleBytes.Length * 8) return false;

        var fullBytes = prefixLength / 8;
        var remainingBits = prefixLength % 8;

        for (var i = 0; i < fullBytes; i++)
        {
            if (ruleBytes[i] != callerBytes[i]) return false;
        }

        if (remainingBits > 0)
        {
            var mask = (byte)(0xFF << (8 - remainingBits));
            if ((ruleBytes[fullBytes] & mask) != (callerBytes[fullBytes] & mask)) return false;
        }

        return true;
    }

    private static async Task WriteForbiddenAsync(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json";

        var response = new ApiResponse<object>
        {
            Success = false,
            Message = message,
            Timestamp = DateTime.UtcNow
        };
        response.Errors.Add("IP restricted");

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
