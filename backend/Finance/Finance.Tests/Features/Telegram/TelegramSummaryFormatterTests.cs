using Finance.Features.Telegram;

namespace Finance.Tests.Features.Telegram;

public class TelegramSummaryFormatterTests
{
    private static TelegramSummary Summary(
        IReadOnlyList<TelegramFixedExpense>? upcoming = null,
        IReadOnlyList<TelegramCardInvoice>? cards = null,
        IReadOnlyList<TelegramAccountBalance>? balances = null) =>
        new(2026, 12, new DateTime(2026, 12, 11, 15, 4, 0), 5000m, 3765.44m, 1234.56m,
            upcoming ?? [], cards ?? [], balances ?? []);

    [Theory]
    [InlineData(0, "0,00")]
    [InlineData(8.75, "8,75")]
    [InlineData(1234.5, "1.234,50")]
    [InlineData(1234567.89, "1.234.567,89")]
    [InlineData(-12, "−12,00")]
    public void Money_FormatsLikeTheApp(decimal value, string expected)
    {
        Assert.Equal(expected, TelegramSummaryFormatter.Money(value));
    }

    [Fact]
    public void Summary_OnlyTheMonth_HasTotalsAndTheUpdateTime()
    {
        var text = TelegramSummaryFormatter.Summary(Summary());

        Assert.Equal(
            "<b>Dezembro 2026</b>\n" +
            "Restante do mês: <b>1.234,56</b>\n" +
            "Receitas 5.000,00 · Despesas 3.765,44\n" +
            "\n" +
            "<i>Atualizado em 11/12 15:04</i>",
            text);
    }

    [Fact]
    public void Summary_Everything_ListsFixedCardsAndBalances()
    {
        var text = TelegramSummaryFormatter.Summary(Summary(
            upcoming: [new(15, "Spotify", 21.90m), new(20, "Aluguel", 1500m)],
            cards:
            [
                new("Nubank", 812.30m, new DateOnly(2027, 1, 10), 300m, new DateOnly(2026, 12, 15)),
                new("Picpay", 0m, new DateOnly(2027, 1, 5), 0m, null)
            ],
            balances: [new("Inter", 2000m), new("Carteira", 50.5m)]));

        Assert.Contains(
            "<b>Fixas ainda este mês</b> (1.521,90, já no restante)\n" +
            "dia 15 · Spotify 21,90\n" +
            "dia 20 · Aluguel 1.500,00\n", text);
        Assert.Contains(
            "<b>Faturas</b>\n" +
            "Nubank: a pagar 300,00 até 15/12 · aberta 812,30 (vence 10/01)\n" +
            "Picpay: aberta 0,00 (vence 05/01)\n", text);
        Assert.Contains(
            "<b>Saldos</b>\n" +
            "Inter 2.000,00\n" +
            "Carteira 50,50\n" +
            "Total 2.050,50\n", text);
    }

    [Fact]
    public void Summary_OneAccount_HasNoTotalLine()
    {
        var text = TelegramSummaryFormatter.Summary(Summary(balances: [new("Inter", 10m)]));

        Assert.DoesNotContain("Total", text);
    }

    [Fact]
    public void Summary_EscapesWhatTheUserTyped()
    {
        var text = TelegramSummaryFormatter.Summary(Summary(upcoming: [new(20, "Luz <casa> & água", 100m)]));

        Assert.Contains("Luz &lt;casa&gt; &amp; água", text);
    }

    [Fact]
    public void MonthCategories_ListsTheGroups()
    {
        var text = TelegramSummaryFormatter.MonthCategories(new TelegramMonthCategories(2026, 12, 600m,
            [new("Moradia", 500m, 2), new("Comida", 100m, 7)]));

        Assert.Equal(
            "<b>Despesas de dezembro 2026</b>: 600,00\n" +
            "\n" +
            "Moradia 500,00\n" +
            "Comida 100,00", text);
    }

    [Fact]
    public void MonthCategories_NothingYet()
    {
        var text = TelegramSummaryFormatter.MonthCategories(new TelegramMonthCategories(2027, 1, 0m, []));

        Assert.Equal("<b>Despesas de janeiro 2027</b>: 0,00\nNenhuma despesa ainda.", text);
    }

    [Fact]
    public void MonthTags_ListsTagsWithHowManyTimes()
    {
        var text = TelegramSummaryFormatter.MonthTags(new TelegramMonthTags(2026, 12,
            [new("Coca", 35m, 4), new("Monster", 10m, 1)]));

        Assert.Equal(
            "<b>Marcadores em dezembro 2026</b>\n" +
            "\n" +
            "#Coca 35,00 (4 vezes)\n" +
            "#Monster 10,00 (1 vez)", text);
    }
}

public class TelegramSummaryFormatterFitTests
{
    [Fact]
    public void Fit_ShortText_StaysTheSame()
    {
        Assert.Equal("abc\ndef", TelegramSummaryFormatter.Fit("abc\ndef"));
    }

    [Fact]
    public void Fit_LongText_CutsAtALineBreak()
    {
        var line = new string('x', 99);
        var text = string.Join("\n", Enumerable.Repeat(line, 60)); // 5999 characters

        var fitted = TelegramSummaryFormatter.Fit(text);

        Assert.True(fitted.Length <= TelegramSummaryFormatter.MaxLength);
        Assert.EndsWith(line + "\n…", fitted);
    }
}
