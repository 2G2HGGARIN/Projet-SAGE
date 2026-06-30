namespace Sage100_Integration_App.ViewModels;

/// <summary>Ligne d'affichage du rapport d'import (projection de ImportRowResult).</summary>
public sealed class ReportLine
{
    public string RowNumber { get; init; } = string.Empty;
    public string Glyph { get; init; } = string.Empty;       // ✔ / ✖
    public string Identifier { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}
