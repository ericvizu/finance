using System.Text;
using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Expenses;
using Finance.Features.Incomes;
using Finance.Features.Imports;
using ClosedXML.Excel;
using NSubstitute;

namespace Finance.Tests.Features.Imports;

public class ImportServiceTests
{
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IExpenseRepository _expenseRepository = Substitute.For<IExpenseRepository>();
    private readonly IIncomeRepository _incomeRepository = Substitute.For<IIncomeRepository>();
    private readonly ImportService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _picpay = new() { Id = Guid.NewGuid(), Name = "Picpay", Type = AccountType.Bank };
    private readonly Account _nubank = new() { Id = Guid.NewGuid(), Name = "Nubank", Type = AccountType.CreditCard };
    private readonly Category _paoDeQueijo = new() { Id = Guid.NewGuid(), Name = "Pão de queijo", Type = CategoryType.Expense };
    private readonly Category _mercado = new() { Id = Guid.NewGuid(), Name = "Mercado", Type = CategoryType.Expense };
    private readonly Category _salario = new() { Id = Guid.NewGuid(), Name = "Salário", Type = CategoryType.Income };

    public ImportServiceTests()
    {
        _paoDeQueijo.Aliases.Add(new CategoryAlias { Alias = "pdq" });
        _accountRepository.GetAllByUserIdAsync(_userId).Returns([_picpay, _nubank]);
        _categoryRepository.GetAllByUserIdAsync(_userId).Returns([_paoDeQueijo, _mercado, _salario]);
        _service = new ImportService(_accountRepository, _categoryRepository, _expenseRepository, _incomeRepository);
    }

    private Task<ImportPreviewResponse> Preview(params string[] lines) =>
        _service.PreviewAsync(_userId,
            new MemoryStream(Encoding.UTF8.GetBytes("Data;Tipo;Descrição;Valor;Conta;Categoria\n" + string.Join("\n", lines))),
            "lancamentos.csv");

    [Fact]
    public async Task PreviewAsync_FindsAccountsAndCategories_ByNameOrAlias_IgnoringCaseAndAccents()
    {
        var result = await Preview(
            "07/12/2026;;Pão de queijo;7,00;PICPAY;pdq",
            "06/12/2026;Receita;Dezembro;5.000,00;picpay;salario",
            "05/12/2026;Despesa;Uber;23,90;Nubank;");

        Assert.Equal(3, result.ReadyCount);
        Assert.Equal(0, result.ErrorCount);
        Assert.Empty(result.UnknownAccounts);
        Assert.Empty(result.UnknownCategories);
        var pdq = result.Rows[0];
        Assert.Equal((2, new DateOnly(2026, 12, 7), CategoryType.Expense, 7m), (pdq.Line, pdq.Date, pdq.Type, pdq.Amount));
        Assert.Equal((_picpay.Id, _paoDeQueijo.Id), (pdq.AccountId, pdq.CategoryId));
        Assert.Equal((CategoryType.Income, _salario.Id, 5000m), (result.Rows[1].Type, result.Rows[1].CategoryId, result.Rows[1].Amount));
        Assert.Null(result.Rows[2].CategoryId); // no category
    }

    [Fact]
    public async Task PreviewAsync_ListsTheUnknownNamesOnce_WithTheClosestSuggestion()
    {
        var result = await Preview(
            "07/12/2026;;Feira;80;Nubank roxo;Mercadinho",
            "08/12/2026;;Feira;60;nubank  roxo;mercadinho",
            "08/12/2026;;Presente;100;Inter;Presentes");

        Assert.Equal(0, result.ReadyCount);
        Assert.Equal(0, result.ErrorCount);
        Assert.Equal(
            [("Nubank roxo", 2, (Guid?)_nubank.Id, "Nubank"), ("Inter", 1, null, null)],
            result.UnknownAccounts.Select(u => (u.Name, u.Lines, u.SuggestionId, u.SuggestionName)));
        Assert.Equal(
            [("Mercadinho", (CategoryType?)CategoryType.Expense, 2, (Guid?)_mercado.Id), ("Presentes", CategoryType.Expense, 1, null)],
            result.UnknownCategories.Select(u => (u.Name, u.Type, u.Lines, u.SuggestionId)));
        Assert.All(result.Rows, r => Assert.Null(r.AccountId));
    }

    [Fact]
    public async Task PreviewAsync_SuggestsByAlias_AndByAFewLettersApart()
    {
        var result = await Preview("07/12/2026;;;7;Picpy;pdqs");

        Assert.Equal(_picpay.Id, Assert.Single(result.UnknownAccounts).SuggestionId);
        Assert.Equal(("Pão de queijo", (Guid?)_paoDeQueijo.Id),
            (result.UnknownCategories[0].SuggestionName, result.UnknownCategories[0].SuggestionId));
    }

    [Fact]
    public async Task PreviewAsync_MarksTheErrorsOfEachRow()
    {
        var result = await Preview(
            ";Despesa;Sem data;10;Picpay;",
            "31/02/2026;Despesa;Data errada;10;Picpay;",
            "07/12/2026;Transferência;Tipo errado;10;Picpay;",
            "07/12/2026;Despesa;Sem valor;;Picpay;",
            "07/12/2026;Despesa;Negativo;-10;Picpay;",
            "07/12/2026;Despesa;Sem conta;10;;",
            "07/12/2026;Despesa;Salário numa despesa;10;Picpay;Salário",
            $"07/12/2026;Despesa;{new string('x', 256)};10;Picpay;");

        Assert.Equal(
            [
                [ImportRowError.MissingDate], [ImportRowError.InvalidDate], [ImportRowError.InvalidType],
                [ImportRowError.MissingAmount], [ImportRowError.InvalidAmount], [ImportRowError.MissingAccount],
                [ImportRowError.CategoryOfOtherType], [ImportRowError.DescriptionTooLong],
            ],
            result.Rows.Select(r => r.Errors.ToArray()));
        Assert.Equal((0, 8), (result.ReadyCount, result.ErrorCount));
        Assert.Null(result.Rows[4].Amount);
        Assert.Empty(result.UnknownCategories);
    }

    [Fact]
    public async Task ImportAsync_SavesEveryRow_AsExpenseOrIncome_InOneSave()
    {
        var result = await _service.ImportAsync(_userId, new ImportRequest([
            new ImportRowRequest(2, CategoryType.Expense, new DateOnly(2026, 12, 7), 7m, _picpay.Id, " Pão de queijo ", _paoDeQueijo.Id),
            new ImportRowRequest(3, CategoryType.Expense, new DateOnly(2026, 12, 8), 23.9m, _nubank.Id),
            new ImportRowRequest(4, CategoryType.Income, new DateOnly(2026, 12, 5), 5000m, _picpay.Id, "Dezembro", _salario.Id),
        ]));

        Assert.Equal(new ImportResultResponse(2, 1, 30.9m, 5000m), result);
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e =>
            e.UserId == _userId && e.AccountId == _picpay.Id && e.CategoryId == _paoDeQueijo.Id && e.Amount == 7m
            && e.Date == new DateOnly(2026, 12, 7) && e.Description == "Pão de queijo"));
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e => e.AccountId == _nubank.Id && e.CategoryId == null && e.Description == ""));
        _incomeRepository.Received(1).Add(Arg.Is<Income>(i => i.CategoryId == _salario.Id && i.Amount == 5000m));
        await _expenseRepository.Received(1).SaveChangesAsync();
    }

    public static TheoryData<ImportRowRequest, string> InvalidRows => new()
    {
        { new ImportRowRequest(5, CategoryType.Expense, new DateOnly(2026, 12, 7), 7m, Guid.NewGuid()), "Line 5: account not found." },
        { new ImportRowRequest(6, CategoryType.Expense, new DateOnly(2026, 12, 7), 7m, null), "Line 6: type, date, amount greater than zero and account are mandatory." },
        { new ImportRowRequest(7, CategoryType.Expense, new DateOnly(2026, 12, 7), 0m, null), "Line 7: type, date, amount greater than zero and account are mandatory." },
    };

    [Theory]
    [MemberData(nameof(InvalidRows))]
    public async Task ImportAsync_SavesNothing_WhenARowIsInvalid(ImportRowRequest invalid, string message)
    {
        var valid = new ImportRowRequest(2, CategoryType.Expense, new DateOnly(2026, 12, 7), 7m, _picpay.Id);

        var error = await Assert.ThrowsAsync<ArgumentException>(() => _service.ImportAsync(_userId, new ImportRequest([valid, invalid])));

        Assert.Equal(message, error.Message);
        _expenseRepository.DidNotReceiveWithAnyArgs().Add(default!);
        await _expenseRepository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task ImportAsync_RefusesACategory_OfTheOtherTypeOrOfAnotherUser()
    {
        var otherType = new ImportRowRequest(2, CategoryType.Income, new DateOnly(2026, 12, 7), 7m, _picpay.Id, null, _mercado.Id);
        var unknown = new ImportRowRequest(3, CategoryType.Expense, new DateOnly(2026, 12, 7), 7m, _picpay.Id, null, Guid.NewGuid());

        var first = await Assert.ThrowsAsync<ArgumentException>(() => _service.ImportAsync(_userId, new ImportRequest([otherType])));
        var second = await Assert.ThrowsAsync<ArgumentException>(() => _service.ImportAsync(_userId, new ImportRequest([unknown])));

        Assert.Equal("Line 2: the category must be of type Income.", first.Message);
        Assert.Equal("Line 3: category not found.", second.Message);
    }

    [Fact]
    public async Task GetTemplateAsync_Csv_IsTheHeaderWithSemicolons()
    {
        var (content, contentType, fileName) = await _service.GetTemplateAsync(_userId, "csv");

        Assert.Equal(("text/csv; charset=utf-8", "modelo-importacao.csv"), (contentType, fileName));
        Assert.Equal("\uFEFFData;Tipo;Descrição;Valor;Conta;Categoria\r\n", Encoding.UTF8.GetString(content));
    }

    [Fact]
    public async Task GetTemplateAsync_Xlsx_ListsTheAccountsAndCategories_AndReadsBackEmpty()
    {
        var (content, _, fileName) = await _service.GetTemplateAsync(_userId, "xlsx");

        Assert.Equal("modelo-importacao.xlsx", fileName);
        using var workbook = new XLWorkbook(new MemoryStream(content));
        Assert.Equal(["Lançamentos", "Como preencher", "Nomes"], workbook.Worksheets.Select(w => w.Name));
        var names = workbook.Worksheet("Nomes");
        Assert.Equal(["Nubank", "Picpay"], [names.Cell(2, 1).GetString(), names.Cell(3, 1).GetString()]);
        Assert.Equal(("Pão de queijo", "Despesa", "pdq"), (names.Cell(3, 3).GetString(), names.Cell(3, 4).GetString(), names.Cell(3, 6).GetString()));
        Assert.Equal(("Salário", "Receita"), (names.Cell(4, 3).GetString(), names.Cell(4, 4).GetString()));
        var preview = await _service.PreviewAsync(_userId, new MemoryStream(content), fileName);
        Assert.Empty(preview.Rows);
    }
}
