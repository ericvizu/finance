namespace Finance.Features.Summary;

// One person (an account of type Person) in the month. Expense in her account = she paid for you;
// income in her account = you paid for her. Balance = PaidForYou - YouPaid: positive, you send her that
// pix; negative, she owes you. The counts say how many expenses or incomes went into each total (a mixed
// purchase counts once per item)
public record PersonBalanceResponse(
    Guid AccountId,
    string Name,
    decimal PaidForYou,
    int PaidForYouCount,
    decimal YouPaid,
    int YouPaidCount,
    decimal Balance
);
