using Finance.Enums;

namespace Finance.Features.Summary;

// An account that spent something in the year (a column of the year table), with its total for the year
public record YearAccountResponse(Guid AccountId, string Name, AccountType Type, decimal Expense);
