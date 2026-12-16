namespace Finance.Features.Telegram;

// What the pinned summary shows, already gathered (TelegramSummaryBuilder) and ready to be written
// (TelegramSummaryFormatter). UpdatedAt is Brasília time
public record TelegramSummary(
    int Year,
    int Month,
    DateTime UpdatedAt,
    decimal Income,
    decimal Expense,
    decimal Remaining,
    IReadOnlyList<TelegramFixedExpense> UpcomingFixed,
    IReadOnlyList<TelegramCardInvoice> Cards,
    IReadOnlyList<TelegramAccountBalance> Balances
);

// A fixed expense of this month still ahead (its day hasn't come); already counted in Remaining
public record TelegramFixedExpense(int Day, string Description, decimal Amount);

// The card's open invoice (still receiving purchases) and, when there is one, the closed one not paid yet
public record TelegramCardInvoice(
    string Name,
    decimal OpenTotal,
    DateOnly? OpenDueDate,
    decimal ClosedRemaining,
    DateOnly? ClosedDueDate,
    DateOnly? OpenClosingDate = null // the day the open invoice closes (purchases from it on go to the next one)
);

public record TelegramAccountBalance(string Name, decimal Balance);

// /mes: the month's expenses by group, the biggest first
public record TelegramMonthCategories(int Year, int Month, decimal TotalExpense, IReadOnlyList<TelegramAmountLine> Groups);

// /marcadores: the month's spending by tag, the biggest first
public record TelegramMonthTags(int Year, int Month, IReadOnlyList<TelegramAmountLine> Tags);

// Units: only tags (the quantities added up, "23 un."); null for categories
public record TelegramAmountLine(string Name, decimal Amount, int Count, int? Units = null);
