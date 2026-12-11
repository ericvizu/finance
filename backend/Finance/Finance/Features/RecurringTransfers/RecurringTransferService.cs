using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.RecurringIncomes;
using Finance.Shared;

namespace Finance.Features.RecurringTransfers;

public class RecurringTransferService : IRecurringTransferService
{
    private readonly IRecurringTransferRepository _repository;
    private readonly IAccountRepository _accountRepository;
    private readonly IRecurringIncomeRepository _recurringIncomeRepository;
    private readonly TimeProvider _timeProvider;

    public RecurringTransferService(
        IRecurringTransferRepository repository,
        IAccountRepository accountRepository,
        IRecurringIncomeRepository recurringIncomeRepository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _accountRepository = accountRepository;
        _recurringIncomeRepository = recurringIncomeRepository;
        _timeProvider = timeProvider;
    }

    public async Task<RecurringTransferResponse> CreateAsync(SaveRecurringTransferRequest request, Guid userId)
    {
        var recurring = new RecurringTransfer { UserId = userId };
        await ApplyAsync(recurring, request, userId);

        _repository.Add(recurring);
        await _repository.SaveChangesAsync();
        return MapToResponse(recurring);
    }

    public async Task<IReadOnlyList<RecurringTransferResponse>> GetAllAsync(Guid userId)
    {
        var list = await _repository.GetAllByUserIdAsync(userId);
        return list.Select(MapToResponse).ToList();
    }

    public async Task<RecurringTransferResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var recurring = await _repository.GetByIdAsync(id, userId);
        return recurring == null ? null : MapToResponse(recurring);
    }

    // Changes apply to the months not generated yet; what was generated stays as it is
    // (a generated month is changed in the transfer itself)
    public async Task<RecurringTransferResponse> UpdateByIdAsync(Guid id, SaveRecurringTransferRequest request, Guid userId)
    {
        var recurring = await _repository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Recurring transfer not found.");

        await ApplyAsync(recurring, request, userId);
        recurring.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync();
        return MapToResponse(recurring);
    }

    // The transfers already generated are kept (they are history)
    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var recurring = await _repository.GetByIdAsync(id, userId);
        if (recurring is null)
        {
            return false;
        }

        _repository.Remove(recurring);
        return await _repository.SaveChangesAsync();
    }

    // Validates the fields and copies them to the entity. Invalid accounts, recurring income, amount or months
    // -> ArgumentException -> 400 via GlobalExceptionHandler
    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    private async Task ApplyAsync(RecurringTransfer recurring, SaveRecurringTransferRequest request, Guid userId)
    {
        var start = FirstDay(request.StartMonth!.Value);
        var end = request.EndMonth.HasValue ? FirstDay(request.EndMonth.Value) : (DateOnly?)null;
        if (end < start)
        {
            throw new ArgumentException("End month cannot be earlier than start month.");
        }

        if (request.FromAccountId == request.ToAccountId)
        {
            throw new ArgumentException("From and to accounts must be different.");
        }
        await CheckAccountAsync(request.FromAccountId!.Value, userId);
        await CheckAccountAsync(request.ToAccountId!.Value, userId);

        if (request.Amount.HasValue == request.RecurringIncomeId.HasValue)
        {
            throw new ArgumentException("Choose either a fixed amount or a recurring income to take the amount from.");
        }

        RecurringIncome? income = null;
        if (request.RecurringIncomeId is { } incomeId)
        {
            income = await _recurringIncomeRepository.GetByIdAsync(incomeId, userId)
                ?? throw new ArgumentException("Recurring income not found.");
        }

        recurring.Description = request.Description.Trim();
        recurring.DayOfMonth = request.DayOfMonth!.Value;
        recurring.FromAccountId = request.FromAccountId!.Value;
        recurring.ToAccountId = request.ToAccountId!.Value;
        recurring.Amount = request.Amount;
        recurring.RecurringIncomeId = request.RecurringIncomeId;
        recurring.RecurringIncome = income;
        recurring.StartMonth = start;
        recurring.EndMonth = end;
    }

    // Between the user's own money: a bank account or cash (paying a card is the invoice's "Pagar")
    private async Task CheckAccountAsync(Guid accountId, Guid userId)
    {
        var account = await _accountRepository.GetByIdAsync(accountId, userId)
            ?? throw new ArgumentException("Account not found.");
        if (account.Type is not (AccountType.Bank or AccountType.Cash))
        {
            throw new ArgumentException("Recurring transfers are only between bank and cash accounts.");
        }
    }

    private static DateOnly FirstDay(DateOnly date) => new(date.Year, date.Month, 1);

    // The month in Brasília time, not the server's (UTC in Docker): at 21h of the last day it's still that month
    private DateOnly CurrentMonth() => FirstDay(BrasiliaClock.Today(_timeProvider));

    private RecurringTransferResponse MapToResponse(RecurringTransfer recurring)
    {
        return new RecurringTransferResponse(
            recurring.Id,
            recurring.Description,
            recurring.Amount,
            recurring.RecurringIncomeId,
            recurring.RecurringIncome?.Description,
            recurring.Amount ?? recurring.RecurringIncome?.Amount ?? recurring.RecurringIncome?.Salary?.NetAmount ?? 0,
            recurring.DayOfMonth,
            recurring.FromAccountId,
            recurring.ToAccountId,
            recurring.StartMonth,
            recurring.EndMonth,
            recurring.LastGeneratedMonth,
            recurring.EndMonth == null || recurring.EndMonth >= CurrentMonth(),
            recurring.CreatedAt
        );
    }
}
