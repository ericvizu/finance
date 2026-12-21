using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Transfers;
using Finance.Shared;

namespace Finance.Features.SavingsGoals;

// Cofrinhos: a Bank or Cash account marked as savings, with an optional goal. The money is the account balance, fed
// by transfers (Guardar); without a target amount it just keeps saving. Removing the cofrinho keeps the account and
// its money
public class SavingsGoalService : ISavingsGoalService
{
    private readonly ISavingsGoalRepository _repository;
    private readonly IAccountRepository _accountRepository;
    private readonly ITransferService _transferService;
    private readonly TimeProvider _timeProvider;

    // Name of the hidden account on the other side of money from or to outside the app
    public const string ExternalAccountName = "Fora do app";

    public SavingsGoalService(
        ISavingsGoalRepository repository,
        IAccountRepository accountRepository,
        ITransferService transferService,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _accountRepository = accountRepository;
        _transferService = transferService;
        _timeProvider = timeProvider;
    }

    // Guardar or Tirar: a transfer between the cofrinho and another account of the user or, without one, "Fora do
    // app" (created on first use), so no other balance changes. Tirar can't take more than the cofrinho has today.
    // Not a cofrinho -> 404; too much -> 400
    public async Task<SavingsGoalResponse> MoveAsync(Guid accountId, SavingsMovementRequest request, Guid userId)
    {
        var goal = await GetByAccountIdAsync(accountId, userId)
            ?? throw new NotFoundException("Savings goal not found.");
        var amount = request.Amount!.Value;
        if (request.Withdraw && amount > goal.Balance)
        {
            throw new ArgumentException($"The cofrinho only has {goal.Balance:0.00}.");
        }

        var otherId = request.OtherAccountId ?? (await GetOrCreateExternalAsync(userId)).Id;
        var (from, to) = request.Withdraw ? (accountId, otherId) : (otherId, accountId);
        await _transferService.CreateAsync(
            new CreateTransferRequest(
                from, to, amount, request.Date,
                $"{(request.Withdraw ? "Tirar" : "Guardar")}: {goal.AccountName}"),
            userId);

        return (await GetByAccountIdAsync(accountId, userId))!;
    }

    private async Task<Account> GetOrCreateExternalAsync(Guid userId)
    {
        var external = await _accountRepository.GetExternalAsync(userId);
        if (external is not null)
        {
            return external;
        }

        // An account of the user may already use the name
        var name = await _accountRepository.ExistsByNameAsync(ExternalAccountName, userId)
            ? $"{ExternalAccountName} (app)"
            : ExternalAccountName;
        external = new Account { UserId = userId, Name = name, Type = AccountType.External };
        _accountRepository.Add(external);
        await _accountRepository.SaveChangesAsync();
        return external;
    }

    public async Task<IReadOnlyList<SavingsGoalResponse>> GetAllAsync(Guid userId)
    {
        var today = BrasiliaClock.Today(_timeProvider);
        var (from, to) = MonthOf(today);
        var rows = await _repository.GetRowsAsync(userId, from, to, today);
        return rows.Select(r => MapToResponse(r, today)).ToList();
    }

    public async Task<SavingsGoalResponse?> GetByAccountIdAsync(Guid accountId, Guid userId)
    {
        var today = BrasiliaClock.Today(_timeProvider);
        var (from, to) = MonthOf(today);
        var row = (await _repository.GetRowsAsync(userId, from, to, today, accountId)).FirstOrDefault();
        return row is null ? null : MapToResponse(row, today);
    }

    // Creates the cofrinho or replaces its goal. Unknown account -> 404; not a Bank or Cash account, a target date
    // without a target amount, or a target date changed to a month already gone -> 400
    public async Task<SavingsGoalResponse> SaveAsync(Guid accountId, SaveSavingsGoalRequest request, Guid userId)
    {
        var account = await _accountRepository.GetByIdAsync(accountId, userId)
            ?? throw new NotFoundException("Account not found.");

        if (account.Type is not (AccountType.Bank or AccountType.Cash))
        {
            throw new ArgumentException("A savings goal needs an account of type Bank or Cash.");
        }

        if (request.TargetDate is not null && request.TargetAmount is null)
        {
            throw new ArgumentException("A target date needs a target amount.");
        }

        var today = BrasiliaClock.Today(_timeProvider);
        var goal = await _repository.GetByAccountIdAsync(accountId, userId);
        // An old goal can keep a date already gone; a new date can't be in a past month
        if (request.TargetDate is { } date && date != goal?.TargetDate && MonthIndex(date) < MonthIndex(today))
        {
            throw new ArgumentException("The target date can't be in a past month.");
        }

        if (goal is null)
        {
            goal = new SavingsGoal { AccountId = accountId };
            _repository.Add(goal);
        }
        else
        {
            goal.UpdatedAt = DateTime.UtcNow;
        }

        goal.TargetAmount = request.TargetAmount;
        goal.TargetDate = request.TargetDate;
        await _repository.SaveChangesAsync();

        return (await GetByAccountIdAsync(accountId, userId))!;
    }

    public async Task<bool> DeleteAsync(Guid accountId, Guid userId)
    {
        var goal = await _repository.GetByAccountIdAsync(accountId, userId);
        if (goal is null)
        {
            return false;
        }

        _repository.Remove(goal);
        return await _repository.SaveChangesAsync();
    }

    private static int MonthIndex(DateOnly date) => date.Year * 12 + date.Month - 1;

    private static (DateOnly From, DateOnly To) MonthOf(DateOnly today)
    {
        var from = new DateOnly(today.Year, today.Month, 1);
        return (from, from.AddMonths(1).AddDays(-1));
    }

    private static SavingsGoalResponse MapToResponse(SavingsGoalRow row, DateOnly today)
    {
        if (row.TargetAmount is not { } target)
        {
            // Just saving: only the balance and what came in this month
            return new SavingsGoalResponse(
                row.AccountId, row.AccountName, null, null, row.Balance, null, null, false, row.SavedThisMonth, null,
                null, row.CreatedAt);
        }

        var remaining = Math.Max(0, target - row.Balance);
        var reached = remaining == 0;
        int? monthsLeft = row.TargetDate is { } date ? Math.Max(1, MonthIndex(date) - MonthIndex(today) + 1) : null;
        decimal? monthlyNeeded = monthsLeft is { } months && !reached
            ? Math.Round(remaining / months, 2, MidpointRounding.AwayFromZero)
            : null;

        return new SavingsGoalResponse(
            row.AccountId,
            row.AccountName,
            target,
            row.TargetDate,
            row.Balance,
            remaining,
            Math.Round(row.Balance / target * 100, 1, MidpointRounding.AwayFromZero),
            reached,
            row.SavedThisMonth,
            monthsLeft,
            monthlyNeeded,
            row.CreatedAt);
    }
}
