namespace Finance.Features.Summary;

// One month ahead. Registered* = what is already in the month (installments, anything dated ahead), with the rules of
// the monthly summary (refunds and people included); Recurring* = fixed incomes and expenses not generated yet;
// Salary = the net expected from the salaries not paid yet (gross - the deductions of the last payslip - the advance
// installment of the month). Income = RegisteredIncome + RecurringIncome + Salary; Expense = RegisteredExpense +
// RecurringExpense; Remaining = Income - Expense; Accumulated = the remainings added up from the first month
public record ProjectionMonthResponse(
    int Year,
    int Month,
    decimal Income,
    decimal Expense,
    decimal Remaining,
    decimal Accumulated,
    decimal RegisteredIncome,
    decimal RegisteredExpense,
    decimal RecurringIncome,
    decimal RecurringExpense,
    decimal Salary
);
