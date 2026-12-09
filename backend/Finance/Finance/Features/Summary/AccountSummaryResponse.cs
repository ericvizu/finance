using Finance.Enums;

namespace Finance.Features.Summary;

// What came in and went out of one account in the month (the Nubank / Picpay / Extra columns of the
// spreadsheet). In a Person account, Income is what you paid for that person: it deducts from the expenses.
// A card with due day and closing counts by its invoice of the month: PeriodFrom and PeriodTo are its period
// (null for any other account, which counts by the calendar month)
public record AccountSummaryResponse(
    Guid AccountId,
    string Name,
    AccountType Type,
    decimal Income,
    decimal Expense,
    DateOnly? PeriodFrom = null,
    DateOnly? PeriodTo = null
);
