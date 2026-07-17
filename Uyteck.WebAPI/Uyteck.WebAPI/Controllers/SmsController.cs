using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Sms;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SmsController : ControllerBase
{
    private readonly ISmsService _sms;

    public SmsController(ISmsService sms) => _sms = sms;

    /// <summary>GET /api/sms/status — check provider configuration</summary>
    [HttpGet("status")]
    public async Task<ActionResult<ApiResponse<SmsStatusDto>>> GetStatus()
    {
        var status = await _sms.GetStatusAsync();
        return Ok(new ApiResponse<SmsStatusDto> { Success = true, Data = status, Message = status.Status });
    }

    /// <summary>POST /api/sms/send — send single SMS</summary>
    [HttpPost("send")]
    [EnableRateLimiting("sms")]
    public async Task<ActionResult<ApiResponse<SmsSendResult>>> Send([FromBody] SendSmsDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.PhoneNumber) || string.IsNullOrWhiteSpace(dto.Message))
            return BadRequest(new ApiResponse<SmsSendResult> { Success = false, Message = "PhoneNumber and Message are required." });

        if (dto.Message.Length > 612)
            return BadRequest(new ApiResponse<SmsSendResult> { Success = false, Message = "SMS too long (max ~4 parts = 612 chars)." });

        var result = await _sms.SendAsync(dto.PhoneNumber, dto.Message);
        return Ok(new ApiResponse<SmsSendResult>
        {
            Success = result.Success,
            Message = result.Success ? "SMS sent successfully" : result.Error,
            Data    = result
        });
    }

    /// <summary>POST /api/sms/send-bulk — send to multiple numbers (max 100)</summary>
    [HttpPost("send-bulk")]
    [EnableRateLimiting("sms")]
    public async Task<ActionResult<ApiResponse<List<SmsSendResult>>>> SendBulk([FromBody] SendBulkSmsDto dto)
    {
        if (dto.PhoneNumbers == null || dto.PhoneNumbers.Count == 0)
            return BadRequest(new ApiResponse<List<SmsSendResult>> { Success = false, Message = "At least one phone number is required." });

        if (dto.PhoneNumbers.Count > 100)
            return BadRequest(new ApiResponse<List<SmsSendResult>> { Success = false, Message = "Maximum 100 numbers per bulk send." });

        var results      = await _sms.SendBulkAsync(dto.PhoneNumbers, dto.Message);
        var successCount = results.Count(r => r.Success);

        return Ok(new ApiResponse<List<SmsSendResult>>
        {
            Success = successCount > 0,
            Message = $"{successCount}/{results.Count} SMS sent",
            Data    = results
        });
    }
}
