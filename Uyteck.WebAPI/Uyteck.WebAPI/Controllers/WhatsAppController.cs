using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.WhatsApp;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class WhatsAppController : ControllerBase
{
    private readonly IWhatsAppService _whatsApp;
    private readonly ILogger<WhatsAppController> _logger;

    public WhatsAppController(IWhatsAppService whatsApp, ILogger<WhatsAppController> logger)
    {
        _whatsApp = whatsApp;
        _logger   = logger;
    }

    /// <summary>
    /// GET /api/whatsapp/status
    /// Check whether the Green API WhatsApp instance is connected (QR scanned).
    /// </summary>
    [HttpGet("status")]
    public async Task<ActionResult<ApiResponse<WhatsAppStatusDto>>> GetStatus()
    {
        var status = await _whatsApp.GetInstanceStatusAsync();
        return Ok(new ApiResponse<WhatsAppStatusDto>
        {
            Success = true,
            Data    = status,
            Message = status.IsConnected ? "WhatsApp instance is connected" : $"WhatsApp instance state: {status.StateInstance}"
        });
    }

    /// <summary>
    /// POST /api/whatsapp/send
    /// Send a WhatsApp message to a single phone number.
    /// Phone must include country code, e.g. 8801712345678
    /// </summary>
    [HttpPost("send")]
    [EnableRateLimiting("whatsapp")]
    public async Task<ActionResult<ApiResponse<WhatsAppSendResult>>> Send([FromBody] SendWhatsAppDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.PhoneNumber) || string.IsNullOrWhiteSpace(dto.Message))
            return BadRequest(new ApiResponse<WhatsAppSendResult> { Success = false, Message = "PhoneNumber and Message are required." });

        if (dto.Message.Length > 4000)
            return BadRequest(new ApiResponse<WhatsAppSendResult> { Success = false, Message = "Message too long (max 4000 chars)." });

        var result = await _whatsApp.SendMessageAsync(dto.PhoneNumber, dto.Message);

        return Ok(new ApiResponse<WhatsAppSendResult>
        {
            Success = result.Success,
            Message = result.Success ? "Message sent successfully" : result.Error,
            Data    = result
        });
    }

    /// <summary>
    /// POST /api/whatsapp/send-bulk
    /// Send the same WhatsApp message to multiple phone numbers.
    /// Max 50 numbers per request.
    /// </summary>
    [HttpPost("send-bulk")]
    [EnableRateLimiting("whatsapp")]
    public async Task<ActionResult<ApiResponse<List<WhatsAppSendResult>>>> SendBulk([FromBody] SendBulkWhatsAppDto dto)
    {
        if (dto.PhoneNumbers == null || dto.PhoneNumbers.Count == 0)
            return BadRequest(new ApiResponse<List<WhatsAppSendResult>> { Success = false, Message = "At least one phone number is required." });

        if (dto.PhoneNumbers.Count > 50)
            return BadRequest(new ApiResponse<List<WhatsAppSendResult>> { Success = false, Message = "Maximum 50 numbers per bulk send." });

        if (string.IsNullOrWhiteSpace(dto.Message))
            return BadRequest(new ApiResponse<List<WhatsAppSendResult>> { Success = false, Message = "Message is required." });

        var results = await _whatsApp.SendBulkAsync(dto.PhoneNumbers, dto.Message);

        var successCount = results.Count(r => r.Success);
        return Ok(new ApiResponse<List<WhatsAppSendResult>>
        {
            Success = successCount > 0,
            Message = $"{successCount}/{results.Count} messages sent",
            Data    = results
        });
    }
}
