using Uyteck.Application.DTOs.Export;

namespace Uyteck.Application.Services.Interfaces;

public interface IExportService
{
    /// <summary>
    /// Export data to Excel format
    /// </summary>
    byte[] ExportToExcel<T>(List<T> data, string sheetName, string title);

    /// <summary>
    /// Export data to PDF format
    /// </summary>
    byte[] ExportToPdf<T>(List<T> data, string title, List<string>? columns = null);
}
