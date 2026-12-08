namespace Finance.Features.Imports;

// What was saved: expenses and incomes, how many and how much
public record ImportResultResponse(
    int ExpenseCount,
    int IncomeCount,
    decimal TotalExpense,
    decimal TotalIncome
);
