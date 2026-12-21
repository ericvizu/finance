using Finance.Entities;
using Finance.Enums;
using Finance.Shared;

namespace Finance.Features.Accounts;

public class AccountService : IAccountService
{
    private readonly IAccountRepository _repository;
    private readonly TimeProvider _timeProvider;

    public AccountService(IAccountRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<AccountResponse?> CreateAsync(CreateAccountRequest request, Guid userId)
    {
        EnsureNotExternal(request.Type);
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
            InitialBalance = request.InitialBalance ?? 0m,
            PixKey = NormalizePixKey(request.PixKey)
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
        var account = await GetVisibleAsync(id, userId);
        return account == null ? null : MapToResponse(account);
    }

    public async Task<AccountResponse?> UpdateByIdAsync(Guid id, UpdateAccountRequest request, Guid userId)
    {
        var account = await GetVisibleAsync(id, userId);
        if (account == null)
        {
            return null;
        }

        EnsureNotExternal(request.Type);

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
        if (request.PixKey is not null)
        {
            account.PixKey = NormalizePixKey(request.PixKey);
        }
        // Its transfers would turn into settlements with a person (or one between two people): not allowed
        if (request.Type == AccountType.Person && account.Type != AccountType.Person
            && await _repository.HasTransfersAsync(id))
        {
            throw new ConflictException("Account has transfers and cannot become a person account.");
        }
        // The card settings only make sense in a credit card: remove them before turning it into something else
        if (account.Type == AccountType.CreditCard && request.Type.HasValue && request.Type != AccountType.CreditCard
            && await _repository.HasCreditCardAsync(id))
        {
            throw new ConflictException("Account has credit card settings; remove them before changing the type.");
        }
        // A savings goal only fits a Bank or Cash account
        if (request.Type is AccountType.CreditCard or AccountType.Person && await _repository.HasSavingsGoalAsync(id))
        {
            throw new ConflictException("Account has a savings goal; remove it before changing the type.");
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
        var  account = await GetVisibleAsync(id, userId);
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
        var account = await GetVisibleAsync(id, userId);
        if (account == null)
        {
            return null;
        }

        // Up to today (Brasília): installments and other future entries come in Upcoming
        var today = BrasiliaClock.Today(_timeProvider);
        var totalIncome = await _repository.GetTotalIncomeAsync(id, today);
        var totalExpense = await _repository.GetTotalExpenseAsync(id, today);
        var totalTransferIn = await _repository.GetTotalTransferInAsync(id, today);
        var totalTransferOut = await _repository.GetTotalTransferOutAsync(id, today);

        return new AccountBalanceResponse(
            account.Id,
            account.InitialBalance,
            totalIncome,
            totalExpense,
            totalTransferIn,
            totalTransferOut,
            account.InitialBalance + totalIncome - totalExpense + totalTransferIn - totalTransferOut,
            await _repository.GetChangeAfterAsync(id, today));
    }

    // "Fora do app" is the app's own: by id it is as if it didn't exist
    private async Task<Account?> GetVisibleAsync(Guid id, Guid userId)
    {
        var account = await _repository.GetByIdAsync(id, userId);
        return account?.Type == AccountType.External ? null : account;
    }

    private static void EnsureNotExternal(AccountType? type)
    {
        if (type == AccountType.External)
        {
            throw new ArgumentException("This account type is reserved by the app.");
        }
    }

    private static AccountResponse MapToResponse(Account account)
    {
        return new AccountResponse(account.Id, account.Name, account.Type, account.InitialBalance, account.CreatedAt,
            account.PixKey);
    }

    // Blank = no pix key
    private static string? NormalizePixKey(string? pixKey) =>
        string.IsNullOrWhiteSpace(pixKey) ? null : pixKey.Trim();
}
