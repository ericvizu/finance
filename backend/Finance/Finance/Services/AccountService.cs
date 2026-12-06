using Finance.DTOs.Account;
using Finance.Entities;
using Finance.Enums;
using Finance.Exceptions;
using Finance.Interfaces;

namespace Finance.Services;

public class AccountService : IAccountService
{
    private readonly IAccountRepository _repository;

    public AccountService(IAccountRepository repository)
    {
        _repository = repository;
    }

    public async Task<AccountResponse?> CreateAsync(CreateAccountRequest request, Guid userId)
    {
        var accountExists =  await _repository.ExistsByNameAsync(request.Name, userId);
        if (accountExists)
        {
            return null;
        }

        var account = new Account()
        {
            UserId = userId,
            Name = request.Name,
            Type = request.Type ?? AccountType.Bank,
            InitialBalance = request.InitialBalance ?? 0m
        };

        _repository.Add(account);
        await _repository.SaveChangesAsync();

        return MapToResponse(account);
    }

    public async Task<IEnumerable<AccountResponse>> GetAllByUserIdAsync(Guid userId, AccountType? type = null)
    {
        var accounts = await _repository.GetAllByUserIdAsync(userId, type);
        return accounts.Select(MapToResponse);
    }

    public async Task<AccountResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var account = await _repository.GetByIdAsync(id, userId);
        return account == null ? null : MapToResponse(account);
    }

    public async Task<AccountResponse?> UpdateByIdAsync(Guid id, UpdateAccountRequest request, Guid userId)
    {
        var account = await _repository.GetByIdAsync(id, userId);
        if (account == null)
        {
            return null;
        }

        // Renaming to a name already used by another account of the same user is not allowed
        if (account.Name != request.Name && await _repository.ExistsByNameAsync(request.Name, userId))
        {
            throw new ConflictException("Account with this name already exists.");
        }

        account.Name = request.Name;
        if (request.InitialBalance.HasValue)
        {
            account.InitialBalance = request.InitialBalance.Value;
        }
        if (request.Type.HasValue)
        {
            account.Type = request.Type.Value;
        }
        account.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync();
        return MapToResponse(account);
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var  account = await _repository.GetByIdAsync(id, userId);
        if (account == null)
        {
            return false;
        }

        // Deleting would erase the transaction history, so the user must remove or move them first
        if (await _repository.HasTransactionsAsync(id))
        {
            throw new ConflictException("Account has transactions and cannot be deleted.");
        }

        _repository.Remove(account);
        await _repository.SaveChangesAsync();
        return true;
    }

    public async Task<AccountBalanceResponse?> GetBalanceAsync(Guid id, Guid userId)
    {
        var account = await _repository.GetByIdAsync(id, userId);
        if (account == null)
        {
            return null;
        }

        var totalIncome = await _repository.GetTotalIncomeAsync(id);
        var totalExpense = await _repository.GetTotalExpenseAsync(id);

        return new AccountBalanceResponse(
            account.Id,
            account.InitialBalance,
            totalIncome,
            totalExpense,
            account.InitialBalance + totalIncome - totalExpense);
    }

    private static AccountResponse MapToResponse(Account account)
    {
        return new AccountResponse(account.Id, account.Name, account.Type, account.InitialBalance, account.CreatedAt);
    }
}
