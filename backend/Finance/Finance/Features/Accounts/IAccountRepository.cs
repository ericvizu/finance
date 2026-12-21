using Finance.Entities;
using Finance.Enums;

namespace Finance.Features.Accounts;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid id, Guid userId);
    Task<IEnumerable<Account>> GetAllByUserIdAsync(Guid userId, AccountType? type = null);
    Task<Account?> GetExternalAsync(Guid userId);
    void Add(Account account);
    Task<bool> ExistsByNameAsync(string name, Guid userId);
    Task<bool> HasTransactionsAsync(Guid accountId);
    Task<decimal> GetTotalIncomeAsync(Guid accountId, DateOnly until);
    Task<decimal> GetTotalExpenseAsync(Guid accountId, DateOnly until);
    Task<decimal> GetChangeAfterAsync(Guid accountId, DateOnly after);
    Task<bool> HasTransfersAsync(Guid accountId);
    Task<bool> HasCreditCardAsync(Guid accountId);
    Task<bool> HasSavingsGoalAsync(Guid accountId);
    Task<decimal> GetTotalTransferInAsync(Guid accountId, DateOnly until);
    Task<decimal> GetTotalTransferOutAsync(Guid accountId, DateOnly until);
    // Every person account of the user, with what was pending before the month and the pix of the month
    Task<IReadOnlyList<PersonLedgerRow>> GetPeopleLedgerAsync(Guid userId, DateOnly from, DateOnly to);
    void Remove(Account account);
    
    Task<bool> SaveChangesAsync();

}