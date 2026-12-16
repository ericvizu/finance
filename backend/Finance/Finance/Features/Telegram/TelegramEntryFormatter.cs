using System.Text;
using Finance.Enums;
using Finance.Features.QuickEntry;
using static Finance.Features.Telegram.TelegramSummaryFormatter;

namespace Finance.Features.Telegram;

// How the bot shows a quick entry before and after saving it (Telegram HTML)
public static class TelegramEntryFormatter
{
    public static string Preview(QuickEntryPreview p)
    {
        var text = new StringBuilder();
        var kind = p.Type == CategoryType.Income ? "Receita" : "Despesa";
        var amount = p.Amount is { } value ? Money(value) : "valor?";
        var account = p.AccountName is { } name ? Escape(name) : "conta?";
        text.Append($"<b>{kind}</b> {amount} · {account}\n");

        if (p.Items == null)
        {
            var category = p.CategoryName is { } c ? Escape(c) : "sem categoria";
            var what = (p.Quantity, p.TagName) switch
            {
                ({ } q, { } tag) => $" · {q}× #{Escape(tag)}",
                ({ } q, null) => $" · {q} un.",
                (null, { } tag) => $" · #{Escape(tag)}",
                _ => ""
            };
            text.Append($"{category}{what}\n");
        }

        text.Append($"{p.Date:dd/MM/yyyy}");
        if (p.Description.Length > 0)
        {
            text.Append($" · {Escape(p.Description)}");
        }

        foreach (var item in p.Items ?? [])
        {
            var itemAmount = item.Amount is { } a ? Money(a) : "valor?";
            var itemCategory = item.CategoryName is { } c ? Escape(c) : "categoria?";
            var line = $"• {itemAmount} {itemCategory}";
            if (item.Quantity is { } q)
            {
                line += item.TagName == null ? $" {q} un." : $" {q}×";
            }
            if (item.TagName is { } tag)
            {
                line += $" #{Escape(tag)}";
            }
            if (item.Description.Length > 0)
            {
                line += $" ({Escape(item.Description)})";
            }
            text.Append('\n').Append(line);
        }
        return text.ToString();
    }

    public static string Missing(QuickEntryPreview p) =>
        Preview(p) + "\n\nFaltou " + string.Join("; ", p.Missing) + ". Mande o texto de novo completo.";

    public static string Saved(QuickEntryPreview p) => "✅ Lançado\n" + Preview(p);

    public static string Canceled(QuickEntryPreview p) => "❌ Cancelado\n<s>" + Preview(p).Replace("\n", "</s>\n<s>") + "</s>";

    public static string Failed(QuickEntryPreview p, string reason) =>
        Preview(p) + $"\n\nNão deu para salvar: {Escape(reason)}";

    public const string Expired = "Esse lançamento expirou (o app reiniciou ou passou um dia). Mande o texto de novo.";

    public const string NoShortcuts = "Você ainda não tem atalhos. Crie no app, em <b>Cadastros › Atalhos</b>.";

    public const string ShortcutsTitle = "Seus atalhos (toque para lançar hoje):";

    public static string AskAmount(string shortcutName) =>
        $"Quanto foi <b>{Escape(shortcutName)}</b>? Mande só o valor (ex.: 23,50).";

    // Two per row, in the shortcuts' order: "Coca Picpay · R$ 8,75" ("R$ ?" when the amount is typed each time)
    public static InlineKeyboardMarkup ShortcutButtons(IEnumerable<(Guid Id, string Name, decimal? Amount)> shortcuts) => new(
        shortcuts
            .Select(s => new InlineKeyboardButton(
                $"{s.Name} · {(s.Amount is { } amount ? Money(amount) : "R$ ?")}", $"sc:{s.Id:N}"))
            .Chunk(2)
            .Select(row => (IReadOnlyList<InlineKeyboardButton>)row)
            .ToList());

    public static InlineKeyboardMarkup Buttons(string pendingId) => new(
    [
        [new InlineKeyboardButton("Salvar", $"qe:save:{pendingId}"), new InlineKeyboardButton("Cancelar", $"qe:cancel:{pendingId}")]
    ]);
}
