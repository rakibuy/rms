using Uyteck.Application.Services.Interfaces;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Drawing;
using System.Reflection;
using System.Text;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Export service using ClosedXML (free, no license required) and QuestPDF
/// </summary>
public class ExportService : IExportService
{
    public ExportService()
    {
        // Set QuestPDF license (Community edition is free for non-commercial use)
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>
    /// Export data to Excel format using ClosedXML (No license required!)
    /// </summary>
    public byte[] ExportToExcel<T>(List<T> data, string sheetName, string title)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(sheetName);

        // Get properties of the type
        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => IsExportableProperty(p))
            .ToList();

        if (!properties.Any() || !data.Any())
        {
            worksheet.Cell(1, 1).Value = "No data to export";
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        // Row counter for placing data
        int currentRow = 1;

        // Add title row (merged cells, centered, styled)
        var titleCell = worksheet.Cell(currentRow, 1);
        titleCell.Value = title;
        titleCell.Style.Font.Bold = true;
        titleCell.Style.Font.FontSize = 14;
        titleCell.Style.Font.FontColor = XLColor.White;
        titleCell.Style.Fill.BackgroundColor = XLColor.FromArgb(79, 129, 189); // Blue
        titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        titleCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        
        // Merge cells for title (span across all columns)
        worksheet.Range(currentRow, 1, currentRow, properties.Count).Merge();
        worksheet.Row(currentRow).Height = 25;
        
        currentRow++; // Move to next row
        
        // Add empty row for spacing
        currentRow++;

        // Add column headers
        for (int i = 0; i < properties.Count; i++)
        {
            var cell = worksheet.Cell(currentRow, i + 1);
            cell.Value = FormatHeaderName(properties[i].Name);
            
            // Style headers - blue background with white text
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(79, 129, 189);
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
        }

        currentRow++; // Move to data rows

        // Add data rows
        for (int i = 0; i < data.Count; i++)
        {
            var item = data[i];
            for (int j = 0; j < properties.Count; j++)
            {
                var value = properties[j].GetValue(item);
                var cell = worksheet.Cell(currentRow + i, j + 1);
                cell.Value = FormatCellValue(value)?.ToString() ?? "";
                
                // Add borders and styling to data cells
                cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            }
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        // Save to memory stream
        using var memoryStream = new MemoryStream();
        workbook.SaveAs(memoryStream);
        return memoryStream.ToArray();
    }

    /// <summary>
    /// Export data to PDF format - simplified approach
    /// </summary>
    public byte[] ExportToPdf<T>(List<T> data, string title, List<string>? columns = null)
    {
        try
        {
            var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => IsExportableProperty(p))
                .ToList();

            // Filter by requested columns if provided
            if (columns != null && columns.Any())
            {
                properties = properties.Where(p => columns.Contains(p.Name, StringComparer.OrdinalIgnoreCase)).ToList();
            }

            if (!properties.Any() || !data.Any())
            {
                // Return empty PDF if no data
                var emptyDoc = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(25);
                        page.Content().Text("No data to export").FontSize(12);
                    });
                });
                var emptyPdf = emptyDoc.GeneratePdf();
                if (emptyPdf != null && emptyPdf.Length > 0)
                    return emptyPdf;
            }

            // Build simple document with QuestPDF
            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(15);

                    page.Header()
                        .Column(headerCol =>
                        {
                            headerCol.Item()
                                .PaddingBottom(10)
                                .Text(title)
                                .SemiBold()
                                .FontSize(14)
                                .FontColor(QuestPDF.Helpers.Colors.Blue.Medium);
                        });

                    page.Content()
                        .Column(col =>
                        {
                            // Create table
                            col.Item().Table(table =>
                            {
                                // Column definitions
                                table.ColumnsDefinition(cd =>
                                {
                                    for (int i = 0; i < properties.Count; i++)
                                    {
                                        cd.RelativeColumn();
                                    }
                                });

                                // Header
                                table.Header(header =>
                                {
                                    foreach (var prop in properties)
                                    {
                                        header.Cell()
                                            .Background(QuestPDF.Helpers.Colors.Blue.Lighten4)
                                            .Border(0.5f)
                                            .Padding(3)
                                            .Text(FormatHeaderName(prop.Name))
                                            .SemiBold()
                                            .FontSize(8);
                                    }
                                });

                                // Rows
                                foreach (var item in data)
                                {
                                    foreach (var prop in properties)
                                    {
                                        var value = prop.GetValue(item);
                                        var text = FormatCellValue(value)?.ToString() ?? "";
                                        
                                        // Truncate long text
                                        if (text.Length > 50)
                                            text = text.Substring(0, 47) + "...";

                                        table.Cell()
                                            .Border(0.5f)
                                            .Padding(2)
                                            .Text(text)
                                            .FontSize(7);
                                    }
                                }
                            });
                        });

                    page.Footer()
                        .Column(footerCol =>
                        {
                            footerCol.Item()
                                .AlignCenter()
                                .BorderTop(0.5f)
                                .PaddingTop(5)
                                .Text(text =>
                                {
                                    text.Span("Page ");
                                    text.CurrentPageNumber();
                                    text.Span(" of ");
                                    text.TotalPages();
                                });
                        });
                });
            });

            var pdfBytes = doc.GeneratePdf();
            
            if (pdfBytes == null || pdfBytes.Length == 0)
            {
                throw new InvalidOperationException("PDF generation returned empty result");
            }

            return pdfBytes;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error generating PDF: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Check if property should be exported
    /// </summary>
    private bool IsExportableProperty(PropertyInfo property)
    {
        // Skip navigation properties and collections
        if (property.PropertyType.IsClass && 
            property.PropertyType != typeof(string) &&
            !property.PropertyType.IsValueType)
        {
            return false;
        }

        // Skip if property has NotMapped or similar attributes
        if (property.GetCustomAttributes().Any(a => a.GetType().Name.Contains("NotMapped")))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Format header name (convert PascalCase to readable format)
    /// </summary>
    private string FormatHeaderName(string name)
    {
        // Insert space before each capital letter (except the first one)
        var result = System.Text.RegularExpressions.Regex.Replace(name, "(\\B[A-Z])", " $1");
        return result;
    }

    /// <summary>
    /// Format cell value for display
    /// </summary>
    private object? FormatCellValue(object? value)
    {
        if (value == null) return "";

        if (value is DateTime dateTime)
        {
            return dateTime.ToString("yyyy-MM-dd HH:mm:ss");
        }

        if (value is bool boolean)
        {
            return boolean ? "Yes" : "No";
        }

        if (value is IEnumerable<string> stringList)
        {
            return string.Join(", ", stringList);
        }

        return value;
    }
}
