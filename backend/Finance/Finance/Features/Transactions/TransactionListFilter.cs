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
}
