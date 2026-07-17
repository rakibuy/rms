// ============================================
// PublicQrController.cs
// Generates a PNG QR code for a table that deep-links to the public digital menu.
// Intentionally has NO [Authorize] and NO RBAC — this is public by design (it's meant to be scanned
// by anyone at the table), and it exposes no data beyond the encoded URL itself.
// ============================================
using Microsoft.AspNetCore.Mvc;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/public/qr")]
public class PublicQrController : ControllerBase
{
    private readonly IQrCodeService _qrCodeService;
    private readonly IPublicMenuService _publicMenuService;
    private readonly IConfiguration _config;
    private readonly ILogger<PublicQrController> _logger;

    public PublicQrController(
        IQrCodeService qrCodeService,
        IPublicMenuService publicMenuService,
        IConfiguration config,
        ILogger<PublicQrController> logger)
    {
        _qrCodeService = qrCodeService;
        _publicMenuService = publicMenuService;
        _config = config;
        _logger = logger;
    }

    /// <summary>Generates and returns a PNG QR code encoding {FrontendUrl}/menu/{branchId}?table={tableId}.
    /// Public — no auth. FrontendUrl uses the same App:FrontendUrl config key already used for email links.</summary>
    [HttpGet("table/{tableId}")]
    public async Task<IActionResult> GetTableQr(int tableId)
    {
        try
        {
            var tableInfo = await _publicMenuService.GetTableInfoAsync(tableId);
            if (tableInfo == null)
            {
                return NotFound(new { success = false, message = "Table not found" });
            }

            var frontendUrl = _config["App:FrontendUrl"] ?? "http://localhost:4200";
            var url = $"{frontendUrl}/menu/{tableInfo.BranchId}?table={tableId}";

            var pngBytes = _qrCodeService.GeneratePng(url);
            return File(pngBytes, "image/png");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating QR code for table {TableId}", tableId);
            return StatusCode(500, new { success = false, message = "Error generating QR code" });
        }
    }

    /// <summary>Generates and returns a PNG QR code encoding {FrontendUrl}/pay/{orderId} — the public,
    /// unauthenticated payment page (Phase 13) where a customer can view their order total and pick a
    /// payment gateway. Public — no auth, no data lookup beyond building the URL (the pay page itself
    /// validates the order exists).</summary>
    [HttpGet("payment/{orderId}")]
    public IActionResult GetPaymentQr(int orderId)
    {
        try
        {
            var frontendUrl = _config["App:FrontendUrl"] ?? "http://localhost:4200";
            var url = $"{frontendUrl}/pay/{orderId}";

            var pngBytes = _qrCodeService.GeneratePng(url);
            return File(pngBytes, "image/png");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating payment QR code for order {OrderId}", orderId);
            return StatusCode(500, new { success = false, message = "Error generating QR code" });
        }
    }
}
