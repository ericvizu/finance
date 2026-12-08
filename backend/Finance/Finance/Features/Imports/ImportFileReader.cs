using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace Finance.Features.Imports;

// A row of the file as text, before it is understood. Line = the line in the spreadsheet (the header is line 1)
public record ImportRawRow(int Line, string Date, string Type, string Description, string Amount, string Account, string Category);

// Reads the filled template: .csv (; , or tab, UTF-8 or the Latin-1 of an Excel in Portuguese) or .xlsx (first
// sheet). The first line is the header: Data, Tipo, Descrição, Valor, Conta and Categoria in any order (case and
// accents don't matter); Data, Valor and Conta are mandatory. Blank lines are skipped
public static class ImportFileReader
{
    public const int MaxRows = 1000;
    public const long MaxBytes = 2 * 1024 * 1024;

    public static readonly string[] Columns = ["Data", "Tipo", "Descrição", "Valor", "Conta", "Categoria"];
    private static readonly string[] Mandatory = ["Data", "Valor", "Conta"];

    public static IReadOnlyList<ImportRawRow> Read(Stream stream, string fileName)
    {
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        if (buffer.Length == 0)
        {
            throw new ArgumentException("The file is empty.");
        }
        if (buffer.Length > MaxBytes)
        {
            throw new ArgumentException("The file cannot exceed 2 MB.");
        }

        var bytes = buffer.ToArray();
        buffer.Position = 0;
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        // An .xlsx is a zip file: starts with "PK"
        var isZip = bytes.Length > 1 && bytes[0] == 'P' && bytes[1] == 'K';
        var lines = extension switch
        {
            ".xlsx" when isZip => ReadXlsx(buffer),
            ".csv" or ".txt" when !isZip => ReadCsv(bytes),
            _ => throw new ArgumentException("Send a .csv or .xlsx file."),
        };
        return ToRows(lines);
    }

    private static IReadOnlyList<ImportRawRow> ToRows(List<(int Line, string[] Cells)> lines)
    {
        if (lines.Count == 0)
        {
            throw new ArgumentException("The file has no header.");
        }

        var header = lines[0].Cells.Select(ImportValueParser.Normalize).ToArray();
        var index = Columns.ToDictionary(c => c, c => Array.IndexOf(header, ImportValueParser.Normalize(c)));
        var missing = Mandatory.Where(c => index[c] < 0).ToList();
        if (missing.Count > 0)
        {
            throw new ArgumentException($"Missing columns: {string.Join(", ", missing)}.");
        }

        var rows = new List<ImportRawRow>();
        foreach (var (line, cells) in lines.Skip(1))
        {
            if (cells.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }
            if (rows.Count == MaxRows)
            {
                throw new ArgumentException($"The file cannot have more than {MaxRows} rows.");
            }

            string Cell(string column) =>
                index[column] >= 0 && index[column] < cells.Length ? cells[index[column]].Trim() : string.Empty;
            rows.Add(new ImportRawRow(line, Cell("Data"), Cell("Tipo"), Cell("Descrição"), Cell("Valor"),
                Cell("Conta"), Cell("Categoria")));
        }
        return rows;
    }

    // Dates become yyyy-MM-dd and numbers keep at most two decimals, so they read like text typed in the CSV
    private static List<(int, string[])> ReadXlsx(Stream stream)
    {
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(stream);
        }
        catch (Exception)
        {
            throw new ArgumentException("The .xlsx file could not be read.");
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.First();
            var used = sheet.RangeUsed();
            if (used is null)
            {
                return [];
            }

            var lastColumn = used.LastColumn().ColumnNumber();
            var lines = new List<(int, string[])>();
            foreach (var row in sheet.Rows(1, used.LastRow().RowNumber()))
            {
                var cells = Enumerable.Range(1, lastColumn).Select(c => CellText(row.Cell(c))).ToArray();
                lines.Add((row.RowNumber(), cells));
            }
            return lines;
        }
    }

    private static string CellText(IXLCell cell)
    {
        var value = cell.Value;
        return value.Type switch
        {
            XLDataType.DateTime => DateOnly.FromDateTime(value.GetDateTime()).ToString("yyyy-MM-dd"),
            XLDataType.Number => Math.Round((decimal)value.GetNumber(), 2).ToString(CultureInfo.InvariantCulture),
            XLDataType.Blank => string.Empty,
            _ => cell.GetFormattedString(),
        };
    }

    private static List<(int, string[])> ReadCsv(byte[] bytes)
    {
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            // Excel in Portuguese saves the CSV in Windows-1252: Latin-1 reads its accents
            text = Encoding.Latin1.GetString(bytes);
        }
        text = text.TrimStart('﻿');

        var firstLine = text.Split('\n')[0];
        var delimiter = new[] { ';', ',', '\t' }.MaxBy(d => firstLine.Count(c => c == d));
        return ParseCsv(text, delimiter);
    }

    // RFC 4180: quotes around a field allow the delimiter and line breaks inside it; "" is a quote
    private static List<(int, string[])> ParseCsv(string text, char delimiter)
    {
        var lines = new List<(int, string[])>();
        var cells = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        var line = 1;
        var start = 1;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
                else
                {
                    if (c == '\n')
                    {
                        line++;
                    }
                    cell.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == delimiter)
            {
                cells.Add(cell.ToString());
                cell.Clear();
            }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }
                cells.Add(cell.ToString());
                cell.Clear();
                lines.Add((start, cells.ToArray()));
                cells.Clear();
                line++;
                start = line;
            }
            else
            {
                cell.Append(c);
            }
        }
        if (cell.Length > 0 || cells.Count > 0)
        {
            cells.Add(cell.ToString());
            lines.Add((start, cells.ToArray()));
        }
        return lines;
    }
}
