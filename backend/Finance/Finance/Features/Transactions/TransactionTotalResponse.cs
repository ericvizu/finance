namespace Finance.Features.Transactions;

// What the filters of the list add up to, across all pages: incomes add and expenses subtract (a refund is an
// income line, like in the list). A transfer only counts when the filter has an account: arriving adds, leaving
// subtracts (without an account, the money just changed accounts). Total = Income - Expense + TransfersIn - TransfersOut
public record TransactionTotalResponse(
    decimal Income,
    decimal Expense,
    decimal TransfersIn,
    decimal TransfersOut,
    decimal Total,
    int Count
);
