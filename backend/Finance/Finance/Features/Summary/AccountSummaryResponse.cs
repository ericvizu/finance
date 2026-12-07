using Finance.Enums;

namespace Finance.Features.Summary;

// What came in and went out of one account in the month (the Nubank / Picpay / Extra columns of the
// spreadsheet). In a Person account, Income is what you paid for that person: it deducts from the expenses
public record AccountSummaryResponse(
    Guid AccountId,
    string Name,
    AccountType Type,
    decimal Income,
    decimal Expense
);
