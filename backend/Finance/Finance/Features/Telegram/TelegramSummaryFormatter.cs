using System.Globalization;
using System.Text;

namespace Finance.Features.Telegram;

// The texts the bot sends, in Telegram's HTML. Money in reais: R$ 1.234,56 (and −R$ 12,00 for negatives)
public static class TelegramSummaryFormatter
{
    private static readonly string[] MonthNames =
    [
        "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
        "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"
    ];

    public static string Summary(TelegramSummary s)
    {
        var text = new StringBuilder();
        text.AppendLine($"<b>{MonthName(s.Month)} {s.Year}</b>");
        text.AppendLine($"Restante do mês: <b>{Money(s.Remaining)}</b>");
        text.AppendLine($"Receitas {Money(s.Income)} · Despesas {Money(s.Expense)}");

        if (s.UpcomingFixed.Count > 0)
        {
            text.AppendLine();
            text.AppendLine($"<b>Fixas ainda este mês</b> ({Money(s.UpcomingFixed.Sum(f => f.Amount))}, já no restante)");
            foreach (var fixedExpense in s.UpcomingFixed)
            {
                text.AppendLine($"dia {fixedExpense.Day} · {Escape(fixedExpense.Description)} {Money(fixedExpense.Amount)}");
            }
        }

        if (s.Cards.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("<b>Faturas</b>");
            foreach (var card in s.Cards)
            {
                var parts = new List<string>();
                if (card.ClosedDueDate is { } closedDue && card.ClosedRemaining > 0)
                {
                    parts.Add($"a pagar {Money(card.ClosedRemaining)} até {Day(closedDue)}");
                }
                // "(fecha 05/01, vence 12/01)", like the Faturas screen
                var dates = new List<string>();
                if (card.OpenClosingDate is { } openClosing)
                {
                    dates.Add($"fecha {Day(openClosing)}");
                }
                if (card.OpenDueDate is { } openDue)
                {
                    dates.Add($"vence {Day(openDue)}");
                }
                parts.Add(dates.Count > 0
                    ? $"aberta {Money(card.OpenTotal)} ({string.Join(", ", dates)})"
                    : $"aberta {Money(card.OpenTotal)}");
                text.AppendLine($"{Escape(card.Name)}: {string.Join(" · ", parts)}");
            }
        }

        if (s.Balances.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("<b>Saldos</b>");
            foreach (var account in s.Balances)
            {
                text.AppendLine($"{Escape(account.Name)} {Money(account.Balance)}");
            }
            if (s.Balances.Count > 1)
            {
                text.AppendLine($"Total {Money(s.Balances.Sum(a => a.Balance))}");
            }
        }

        text.AppendLine();
        text.Append($"<i>Atualizado em {s.UpdatedAt:dd/MM HH:mm}</i>");
        return Lines(text);
    }

    public static string MonthCategories(TelegramMonthCategories m)
    {
        var text = new StringBuilder();
        text.AppendLine($"<b>Despesas de {MonthName(m.Month).ToLowerInvariant()} {m.Year}</b>: {Money(m.TotalExpense)}");
        if (m.Groups.Count == 0)
        {
            text.Append("Nenhuma despesa ainda.");
            return Lines(text);
        }

        text.AppendLine();
        foreach (var group in m.Groups)
        {
            text.AppendLine($"{Escape(group.Name)} {Money(group.Amount)}");
        }
        return Lines(text).TrimEnd();
    }

    public static string MonthTags(TelegramMonthTags m)
    {
        var text = new StringBuilder();
        text.AppendLine($"<b>Marcadores em {MonthName(m.Month).ToLowerInvariant()} {m.Year}</b>");
        if (m.Tags.Count == 0)
        {
            text.Append("Nada marcado este mês.");
            return Lines(text);
        }

        text.AppendLine();
        foreach (var tag in m.Tags)
        {
            // "(8 vezes · 23 un. · R$ 1,91 cada)": the units only when a quantity was written somewhere
            var parts = new List<string> { tag.Count == 1 ? "1 vez" : $"{tag.Count} vezes" };
            var units = tag.Units ?? tag.Count;
            if (units != tag.Count)
            {
                parts.Add($"{units} un.");
            }
            if (units > 0)
            {
                parts.Add($"{Money(Math.Round(tag.Amount / units, 2))} cada");
            }
            text.AppendLine($"#{Escape(tag.Name)} {Money(tag.Amount)} ({string.Join(" · ", parts)})");
        }
        return Lines(text).TrimEnd();
    }

    // AppendLine writes \r\n on Windows; Telegram and the tests expect \n
    private static string Lines(StringBuilder text) => text.ToString().Replace("\r\n", "\n");

    public static string MonthName(int month) => MonthNames[month - 1];

    // Telegram refuses texts over 4096 characters: cut at a line break (every line closes its own tags)
    public const int MaxLength = 4096;

    public static string Fit(string html)
    {
        if (html.Length <= MaxLength)
        {
            return html;
        }

        var cut = html.LastIndexOf('\n', MaxLength - 2);
        return html[..(cut > 0 ? cut : MaxLength - 2)] + "\n…";
    }

    // 1234.5 -> "R$ 1.234,50"; -12 -> "−R$ 12,00" (minus sign, like the app)
    public static string Money(decimal value)
    {
        var text = Math.Abs(value).ToString("#,##0.00", CultureInfo.InvariantCulture)
            .Replace(",", "#").Replace(".", ",").Replace("#", ".");
        return value < 0 ? "−R$ " + text : "R$ " + text;
    }

    private static string Day(DateOnly date) => date.ToString("dd/MM", CultureInfo.InvariantCulture);

    // What came from the user (names, descriptions) can't break the HTML
    // (Telegram needs only these three; HtmlEncode would also turn accents into &#225;)
    public static string Escape(string? text) =>
        (text ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
