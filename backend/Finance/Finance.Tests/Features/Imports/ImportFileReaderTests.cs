using System.Text;
using ClosedXML.Excel;
using Finance.Features.Imports;

namespace Finance.Tests.Features.Imports;

public class ImportFileReaderTests
{
    private static IReadOnlyList<ImportRawRow> Csv(string text, Encoding? encoding = null) =>
        ImportFileReader.Read(new MemoryStream((encoding ?? Encoding.UTF8).GetBytes(text)), "lancamentos.csv");

    [Fact]
    public void Read_Csv_WithSemicolons_QuotesAndColumnsInAnyOrder()
    {
        var rows = Csv("Valor;Conta;Data;Descrição;Categoria;Tipo\r\n"
            + "32,50;Picpay;07/12/2026;\"Almoço; com \"\"todos\"\"\";Comida;Despesa\r\n"
            + ";;;;;\r\n"
            + "1.500,00;Picpay;05/12/2026;Freela;;Receita\r\n");

        Assert.Equal(2, rows.Count);
        Assert.Equal(new ImportRawRow(2, "07/12/2026", "Despesa", "Almoço; com \"todos\"", "32,50", "Picpay", "Comida"), rows[0]);
        Assert.Equal(4, rows[1].Line); // the blank line is skipped, the line number stays the spreadsheet's
        Assert.Equal("Receita", rows[1].Type);
    }

    [Fact]
    public void Read_Csv_WithCommas_AndOnlyTheMandatoryColumns()
    {
        var rows = Csv("data,valor,conta\n2026-12-07,32.50,Nubank\n");

        Assert.Equal(new ImportRawRow(2, "2026-12-07", "", "", "32.50", "Nubank", ""), Assert.Single(rows));
    }

    [Fact]
    public void Read_Csv_SavedByExcelInLatin1_KeepsTheAccents()
    {
        var rows = Csv("Data;Descrição;Valor;Conta\n07/12/2026;Pão de queijo;7;Picpay\n", Encoding.Latin1);

        Assert.Equal("Pão de queijo", Assert.Single(rows).Description);
    }

    [Fact]
    public void Read_Throws_WhenAMandatoryColumnIsMissing()
    {
        var error = Assert.Throws<ArgumentException>(() => Csv("Data;Descrição\n07/12/2026;Almoço\n"));
        Assert.Equal("Missing columns: Valor, Conta.", error.Message);
    }

    [Fact]
    public void Read_Throws_WhenTheFileIsNotCsvOrXlsx()
    {
        Assert.Throws<ArgumentException>(() => ImportFileReader.Read(new MemoryStream([1, 2, 3]), "foto.png"));
        Assert.Throws<ArgumentException>(() => ImportFileReader.Read(new MemoryStream([1, 2, 3]), "fake.xlsx"));
        Assert.Throws<ArgumentException>(() => ImportFileReader.Read(new MemoryStream(), "vazio.csv"));
    }

    [Fact]
    public void Read_Throws_WhenThereAreMoreThan1000Rows()
    {
        var text = new StringBuilder("Data;Valor;Conta\n");
        for (var i = 0; i < 1001; i++)
        {
            text.Append("07/12/2026;1;Picpay\n");
        }

        Assert.Throws<ArgumentException>(() => Csv(text.ToString()));
    }

    [Fact]
    public void Read_Xlsx_DatesAndNumbersOfTheCells()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Lançamentos");
        string[] header = ["Data", "Tipo", "Descrição", "Valor", "Conta", "Categoria"];
        for (var i = 0; i < header.Length; i++)
        {
            sheet.Cell(1, i + 1).Value = header[i];
        }
        sheet.Cell(2, 1).Value = new DateTime(2026, 12, 7);
        sheet.Cell(2, 2).Value = "Despesa";
        sheet.Cell(2, 3).Value = "Mercado";
        sheet.Cell(2, 4).Value = 412.9;
        sheet.Cell(2, 5).Value = "Picpay";
        sheet.Cell(3, 1).Value = "08/12/2026"; // typed as text
        sheet.Cell(3, 4).Value = 1234.567;
        sheet.Cell(3, 5).Value = "Nubank";
        var file = new MemoryStream();
        workbook.SaveAs(file);
        file.Position = 0;

        var rows = ImportFileReader.Read(file, "Lançamentos.XLSX");

        Assert.Equal(new ImportRawRow(2, "2026-12-07", "Despesa", "Mercado", "412.9", "Picpay", ""), rows[0]);
        Assert.Equal(new ImportRawRow(3, "08/12/2026", "", "", "1234.57", "Nubank", ""), rows[1]);
    }
}
