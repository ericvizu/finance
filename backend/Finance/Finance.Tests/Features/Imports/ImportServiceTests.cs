using System.Text;
using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Imports;
using NSubstitute;

namespace Finance.Tests.Features.Imports;

public class ImportServiceTests
{
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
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
        _service = new ImportService(_accountRepository, _categoryRepository);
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
}
