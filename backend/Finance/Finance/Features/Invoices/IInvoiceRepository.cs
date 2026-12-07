using Finance.Entities;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Features.Invoices;

public interface IInvoiceRepository
{
    // Transaction with a per-user lock: two generations at the same time run one after the other
    Task<IDbContextTransaction> BeginGenerationAsync(Guid userId);
    // Invoices of one card by closing date, tracked (generation and the neighbors of an invoice)
    Task<List<Invoice>> GetByAccountIdAsync(Guid accountId);
    // With the card account, by card and closing date; only one card when accountId is informed
    Task<IReadOnlyList<Invoice>> GetAllByUserIdAsync(Guid userId, Guid? accountId = null);
    Task<Invoice?> GetByIdAsync(Guid id, Guid userId);
    // First and last day with an expense or income in the account (null without any)
    Task<(DateOnly? First, DateOnly? Last)> GetMovementRangeAsync(Guid accountId);
    // Expenses / incomes of the accounts by day in [from, to)
    Task<IReadOnlyList<DailyAmount>> GetDailyExpensesAsync(IReadOnlyCollection<Guid> accountIds, DateOnly from, DateOnly to);
    Task<IReadOnlyList<DailyAmount>> GetDailyIncomesAsync(IReadOnlyCollection<Guid> accountIds, DateOnly from, DateOnly to);
    // Sum of the transfers that pay each invoice
    Task<IReadOnlyDictionary<Guid, decimal>> GetPaidAsync(IReadOnlyCollection<Guid> invoiceIds);
    void Add(Invoice invoice);

    Task<bool> SaveChangesAsync();
}
