namespace Finance.Features.Summary;

// One person (an account of type Person) in the month. Expense in her account = she paid for you;
// income in her account = you paid for her. Balance = PaidForYou - YouPaid: positive, you send her that
// pix; negative, she owes you. The counts say how many expenses or incomes went into each total (a mixed
// purchase counts once per item).
// Settlements are transfers between her account and yours (the pix): Settled = what you sent her minus what she
// sent you in the month. CarriedOver = what was still pending before the month (same sign as Balance), and
// Pending = CarriedOver + Balance - Settled: positive, you still owe her; negative, she still owes you; zero, settled
public record PersonBalanceResponse(
    Guid AccountId,
    string Name,
    decimal PaidForYou,
    int PaidForYouCount,
    decimal YouPaid,
    int YouPaidCount,
    decimal Balance,
    decimal Settled = 0,
    decimal CarriedOver = 0,
    decimal Pending = 0,
    string? PixKey = null
);
