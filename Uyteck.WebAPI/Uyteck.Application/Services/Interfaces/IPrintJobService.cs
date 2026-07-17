using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.PrintJob;
using Uyteck.Core.Entities;

namespace Uyteck.Application.Services.Interfaces;

public interface IPrintJobService
{
    /// <summary>Resolves the default Printer for the branch + document-type-mapped printer type
    /// (KITCHEN_TICKET → KITCHEN, RECEIPT → INVOICE, falling back to THERMAL if no INVOICE printer is
    /// configured — see code comment), creates a PrintJob row, and immediately marks it SENT since there
    /// is no real hardware transmission step to await in this build. Never throws — callers (OrderService
    /// hooks) wrap this in try/catch anyway per the project's additive-hook safety convention, but this
    /// method itself is defensive so a missing printer config never blocks the caller.</summary>
    Task<PrintJob> CreateJobAsync(string documentType, string referenceType, int referenceId, int branchId);

    Task<PagedResult<PrintJobDto>> GetHistoryAsync(PrintJobFilterDto filter);
}
