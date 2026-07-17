namespace Uyteck.Application.DTOs.Export;

using DocumentFormat.OpenXml.Bibliography;
using System.Text.Json.Serialization;

public enum ExportFormat
{
    Excel = 0,
    PDF = 1
}

public enum ExportScope
{
    All = 0,
    Selected = 1,
    CurrentPage = 2,
    DateRange = 3
}

public class ExportRequest
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ExportFormat Format { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ExportScope Scope { get; set; }

    public string? Title { get; set; }

    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

   
}
