using System;
using System.Collections.Generic;
using ClosedXML.Excel;

namespace Sage100.Integration.Core.Sources;

/// <summary>
/// Lecteur de fichiers Excel (.xlsx) via ClosedXML. La première ligne de la plage
/// utilisée est l'en-tête. Les valeurs typées d'Excel (nombres, dates) sont
/// conservées telles quelles afin que la conversion vers les types Sage soit pilotée
/// par le mapping plutôt que par le format de cellule.
/// </summary>
public sealed class ExcelSourceReader : ISourceReader
{
    private readonly string _path;
    private readonly string? _sheetName;

    public ExcelSourceReader(string path, string? sheetName = null)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
        _sheetName = sheetName;
    }

    public SourceTable Read()
    {
        using var workbook = new XLWorkbook(_path);
        var sheet = _sheetName is null
            ? workbook.Worksheet(1)
            : workbook.Worksheet(_sheetName);

        var range = sheet.RangeUsed();
        if (range is null)
            return new SourceTable(Array.Empty<string>(), Array.Empty<SourceRow>());

        var rowsUsed = range.RowsUsed();
        var columns = new List<string>();
        var dataRows = new List<SourceRow>();

        int rowIndex = 0;
        foreach (var row in rowsUsed)
        {
            if (rowIndex == 0)
            {
                foreach (var cell in row.Cells())
                    columns.Add(cell.GetString().Trim());
            }
            else
            {
                var values = new Dictionary<string, object?>(columns.Count, StringComparer.OrdinalIgnoreCase);
                for (int c = 0; c < columns.Count; c++)
                {
                    var cell = row.Cell(c + 1);
                    values[columns[c]] = ReadCell(cell);
                }
                dataRows.Add(new SourceRow(rowIndex, values));
            }
            rowIndex++;
        }

        return new SourceTable(columns, dataRows);
    }

    private static object? ReadCell(IXLCell cell)
    {
        if (cell.IsEmpty()) return null;
        return cell.Value.Type switch
        {
            XLDataType.Number => cell.Value.GetNumber(),
            XLDataType.DateTime => cell.Value.GetDateTime(),
            XLDataType.Boolean => cell.Value.GetBoolean(),
            XLDataType.TimeSpan => cell.Value.GetTimeSpan(),
            _ => cell.GetString()
        };
    }
}
