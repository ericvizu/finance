using System.Text;
using ClosedXML.Excel;
using Finance.Entities;
using Finance.Enums;

namespace Finance.Features.Imports;

// The template to fill. CSV: only the header, with ";" (what Excel in Portuguese opens in columns) and UTF-8 with
// BOM (so it keeps the accents). XLSX: the sheet Lançamentos with the header, date and money formats and lists of
// Tipo, Conta and Categoria (typing something else, like an alias, is still allowed); Como preencher with the rules
// and an example; Nomes with the user's accounts and categories (with group and aliases)
public static class ImportTemplateWriter
{
    public const string CsvContentType = "text/csv; charset=utf-8";
    public const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const int Rows = ImportFileReader.MaxRows + 1;

    public static byte[] Csv()
    {
        var header = string.Join(';', ImportFileReader.Columns) + "\r\n";
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(header)];
    }

    public static byte[] Xlsx(IReadOnlyList<Account> accounts, IReadOnlyList<Category> categories)
    {
        using var workbook = new XLWorkbook();
        var entries = workbook.AddWorksheet("Lançamentos");
        var help = workbook.AddWorksheet("Como preencher");
        var names = workbook.AddWorksheet("Nomes");

        // Nomes: accounts in A, categories in C to F
        Header(names, ["Conta", "", "Categoria", "Tipo", "Grupo", "Apelidos"]);
        names.Cell(1, 2).Clear();
        var accountNames = accounts.Select(a => a.Name).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        for (var i = 0; i < accountNames.Count; i++)
        {
            names.Cell(i + 2, 1).Value = accountNames[i];
        }
        var byId = categories.ToDictionary(c => c.Id);
        var ordered = categories.OrderBy(c => c.Type).ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var c = ordered[i];
            names.Cell(i + 2, 3).Value = c.Name;
            names.Cell(i + 2, 4).Value = c.Type == CategoryType.Income ? "Receita" : "Despesa";
            names.Cell(i + 2, 5).Value = c.ParentId is { } parent && byId.TryGetValue(parent, out var p) ? p.Name : "";
            names.Cell(i + 2, 6).Value = string.Join(", ", c.Aliases.Select(a => a.Alias).Order());
        }
        names.Columns().AdjustToContents(1, 1 + Math.Max(accountNames.Count, ordered.Count));

        // Lançamentos
        Header(entries, ImportFileReader.Columns);
        entries.SheetView.FreezeRows(1);
        entries.Column(1).Width = 12;
        entries.Column(2).Width = 10;
        entries.Column(3).Width = 36;
        entries.Column(4).Width = 12;
        entries.Column(5).Width = 18;
        entries.Column(6).Width = 20;
        entries.Range(2, 1, Rows, 1).Style.DateFormat.Format = "dd/mm/yyyy";
        entries.Range(2, 4, Rows, 4).Style.NumberFormat.Format = "#,##0.00";
        List(entries.Range(2, 2, Rows, 2), v => v.List("\"Despesa,Receita\""));
        if (accountNames.Count > 0)
        {
            List(entries.Range(2, 5, Rows, 5), v => v.List(names.Range(2, 1, accountNames.Count + 1, 1)));
        }
        if (ordered.Count > 0)
        {
            List(entries.Range(2, 6, Rows, 6), v => v.List(names.Range(2, 3, ordered.Count + 1, 3)));
        }

        // Como preencher
        var account = accountNames.FirstOrDefault() ?? "Picpay";
        var expense = ordered.FirstOrDefault(c => c.Type == CategoryType.Expense)?.Name ?? "Mercado";
        var income = ordered.FirstOrDefault(c => c.Type == CategoryType.Income)?.Name ?? "Salário";
        string[] lines =
        [
            "Como preencher a aba Lançamentos",
            "",
            "Uma linha por lançamento. A primeira linha (os títulos) fica como está; as colunas podem mudar de ordem.",
            "Data (obrigatória): 31/12/2026.",
            "Tipo: Despesa ou Receita. Vazio = Despesa.",
            "Descrição: até 255 caracteres.",
            "Valor (obrigatório): maior que zero, sem sinal. 1.234,56 ou 1234,56.",
            "Conta (obrigatória): o nome de uma conta sua (aba Nomes).",
            "Categoria: o nome ou um apelido de uma categoria do mesmo tipo (aba Nomes). Vazio = sem categoria.",
            "Maiúsculas, acentos e espaços a mais não importam. Nome que o app não conhece aparece na prévia para",
            "você escolher a conta ou a categoria certa (e, na categoria, guardar o nome como apelido).",
            "Até 1000 linhas. Nada é salvo antes de você conferir a prévia e confirmar.",
            "",
            "Exemplo",
        ];
        for (var i = 0; i < lines.Length; i++)
        {
            help.Cell(i + 1, 1).Value = lines[i];
        }
        help.Cell(1, 1).Style.Font.Bold = true;
        help.Cell(lines.Length, 1).Style.Font.Bold = true;
        var exampleRow = lines.Length + 1;
        Header(help, ImportFileReader.Columns, exampleRow);
        object[][] examples =
        [
            [new DateTime(2026, 12, 7), "Despesa", "Almoço", 32.5, account, expense],
            [new DateTime(2026, 12, 8), "", "Compra do mês", 412.9, account, expense],
            [new DateTime(2026, 12, 5), "Receita", "Freela", 1500, account, income],
        ];
        for (var r = 0; r < examples.Length; r++)
        {
            for (var c = 0; c < examples[r].Length; c++)
            {
                var cell = help.Cell(exampleRow + 1 + r, c + 1);
                cell.Value = examples[r][c] switch
                {
                    DateTime d => d,
                    double n => n,
                    int n => n,
                    var other => other.ToString(),
                };
            }
        }
        help.Range(exampleRow + 1, 1, exampleRow + 3, 1).Style.DateFormat.Format = "dd/mm/yyyy";
        help.Range(exampleRow + 1, 4, exampleRow + 3, 4).Style.NumberFormat.Format = "#,##0.00";
        help.Column(1).Width = 14;
        help.Columns(2, 6).Width = 16;

        entries.SetTabActive();
        using var file = new MemoryStream();
        workbook.SaveAs(file);
        return file.ToArray();
    }

    private static void Header(IXLWorksheet sheet, IReadOnlyList<string> titles, int row = 1)
    {
        for (var i = 0; i < titles.Count; i++)
        {
            var cell = sheet.Cell(row, i + 1);
            cell.Value = titles[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#EEF0F3");
        }
    }

    // A dropdown that still accepts what isn't in it (aliases, a new name to fix in the preview)
    private static void List(IXLRange range, Action<IXLDataValidation> configure)
    {
        var validation = range.CreateDataValidation();
        configure(validation);
        validation.IgnoreBlanks = true;
        validation.ShowErrorMessage = false;
    }
}
