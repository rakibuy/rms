using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Printer;

namespace Uyteck.Application.Services.Interfaces;

public interface IPrinterService
{
    Task<PrinterDto?> GetByIdAsync(int id);
    Task<PagedResult<PrinterDto>> GetPagedAsync(PrinterFilterDto filter);
    Task<PrinterDto> CreateAsync(CreatePrinterDto dto);
    Task<PrinterDto> UpdateAsync(int id, CreatePrinterDto dto);
    Task<bool> DeleteAsync(int id);

    /// <summary>Unsets any other default printer for the same (BranchId, PrinterType) combo, then sets
    /// this one as default. Enforced here in the service layer, not via a DB constraint.</summary>
    Task<PrinterDto> SetDefaultAsync(int printerId);

    /// <summary>Resolves the default active Printer for a branch+type combo, or null if none configured.
    /// Used by PrintJobService to route a newly created print job.</summary>
    Task<Uyteck.Core.Entities.Printer?> GetDefaultForBranchAndTypeAsync(int branchId, string printerType);
}
