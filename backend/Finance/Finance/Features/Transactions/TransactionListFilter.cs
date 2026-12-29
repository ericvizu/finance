using System.ComponentModel.DataAnnotations;
using Finance.Enums;
using Finance.Shared;

namespace Finance.Features.Transactions;

// Filters of the unified list, e.g. GET api/transaction?type=Expense&from=2026-01-01&to=2026-01-31
// Same filters as the expense and income lists, plus the type. A group in categoryId also brings
// the transactions of its subcategories (transfers have no category, so they don't match it);
// accountId brings the transfers that left or arrived in the account
public class TransactionListFilter : TransactionFilter
{
    // Only expenses, incomes or transfers; all of them when not informed
    public TransactionType? Type { get; set; }

    // Text in the description of the transaction or of one of its items, ignoring case and accents
    // ("coca" finds "Coca-Cola" and "COCA"). On a mixed purchase found by an item, the total counts only
    // the items found
    [StringLength(100)]
    public string? Search { get; set; }

    // Expenses with one of these tags (?tagIds=...&tagIds=...), or with an item that has one; on a mixed purchase
    // the total counts only those items. Incomes and transfers have no tag, so filtering by one leaves them out
    public List<Guid>? TagIds { get; set; }
    
    public int? Year { get; set; }
    public int? Month { get; set; }

    // The ILIKE pattern of Search ("%coca%"), with % and _ typed by the user taken literally; null without a search
    public string? SearchPattern()
    {
        var text = Search?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var escaped = text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{escaped}%";
    }
    
    public void ValidateMonth()
    {
        if (Year.HasValue != Month.HasValue)
        {
            throw new ArgumentException("'year' and 'month' must be informed together.");
        }

        if (Year is < 2000 or > 2100 || Month is < 1 or > 12)
        {
            throw new ArgumentException("Invalid month.");
        }
    }
}
