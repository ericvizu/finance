using Finance.Entities;
using Finance.Enums;

namespace Finance.Features.Accounts;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid id, Guid userId);
    Task<IEnumerable<Account>> GetAllByUserIdAsync(Guid userId, AccountType? type = null);
    void Add(Account account);
    Task<bool> ExistsByNameAsync(string name, Guid userId);
    Task<bool> HasTransactionsAsync(Guid accountId);
    Task<decimal> GetTotalIncomeAsync(Guid accountId);
    Task<decimal> GetTotalExpenseAsync(Guid accountId);
    Task<bool> HasTransfersAsync(Guid accountId);
    Task<bool> HasCreditCardAsync(Guid accountId);
    Task<bool> HasSavingsGoalAsync(Guid accountId);
    Task<decimal> GetTotalTransferInAsync(Guid accountId);
    Task<decimal> GetTotalTransferOutAsync(Guid accountId);
    // Every person account of the user, with what was pending before the month and the pix of the month
    Task<IReadOnlyList<PersonLedgerRow>> GetPeopleLedgerAsync(Guid userId, DateOnly from, DateOnly to);
    void Remove(Account account);
    
    Task<bool> SaveChangesAsync();

}