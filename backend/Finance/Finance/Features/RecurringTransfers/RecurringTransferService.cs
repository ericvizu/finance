using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.RecurringIncomes;
using Finance.Features.Transfers;
using Finance.Shared;

namespace Finance.Features.RecurringTransfers;

public class RecurringTransferService : IRecurringTransferService
{
    private readonly IRecurringTransferRepository _repository;
    private readonly IAccountRepository _accountRepository;
    private readonly IRecurringIncomeRepository _recurringIncomeRepository;
    private readonly IRecurringIncomeService _recurringIncomeService;
    private readonly ITransferRepository _transferRepository;
    private readonly TimeProvider _timeProvider;

    public RecurringTransferService(
        IRecurringTransferRepository repository,
        IAccountRepository accountRepository,
        IRecurringIncomeRepository recurringIncomeRepository,
        IRecurringIncomeService recurringIncomeService,
        ITransferRepository transferRepository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _accountRepository = accountRepository;
        _recurringIncomeRepository = recurringIncomeRepository;
        _recurringIncomeService = recurringIncomeService;
        _transferRepository = transferRepository;
        _timeProvider = timeProvider;
    }

    // Generates every month still missing up to the current one: each becomes a regular transfer on its day, which
    // the user can then adjust. With a fixed amount, like the recurring expenses. Taking a recurring income's amount,
    // the month needs that income first (so the recurring incomes are generated before): the transfer takes what it
    // brought that month, on the transfer's day or the day the income arrived, if later. While the current month's
    // income hasn't arrived, the month waits (the next generation tries again); a past month without it is skipped.
    // Each month is generated once (LastGeneratedMonth), so a deleted month doesn't come back. One transaction under
    // the per-user lock, so two tabs opening at once don't generate twice
    public async Task<GenerateRecurringTransfersResponse> GenerateAsync(Guid userId)
    {
        await _recurringIncomeService.GenerateAsync(userId);

        await using var transaction = await _repository.BeginGenerationAsync(userId);

        var current = CurrentMonth();
        var generated = new List<(RecurringTransfer Recurring, DateOnly Month, Transfer Transfer)>();

        foreach (var recurring in await _repository.GetPendingAsync(userId, current))
        {
            var from = recurring.LastGeneratedMonth?.AddMonths(1) ?? recurring.StartMonth;
            var to = recurring.EndMonth is { } end && end < current ? end : current;
            DateOnly? done = null;

            for (var month = from; month <= to; month = month.AddMonths(1))
            {
                var amount = recurring.Amount;
                var date = DayIn(month, recurring.DayOfMonth);

                if (amount == null)
                {
                    var income = await _recurringIncomeRepository.GetByIdAsync(recurring.RecurringIncomeId!.Value, userId);
                    var ofMonth = income == null ? null : await _repository.GetIncomeOfMonthAsync(income, month);
                    if (ofMonth == null)
                    {
                        if (month < current)
                        {
                            done = month; // the income never came that month: nothing to send
                            continue;
                        }
                        break; // this month's income hasn't arrived yet: wait for it
                    }

                    amount = ofMonth.Amount;
                    if (ofMonth.LastDate > date)
                    {
                        date = ofMonth.LastDate;
                    }
                }

                var transfer = new Transfer
                {
                    UserId = userId,
                    FromAccountId = recurring.FromAccountId,
                    ToAccountId = recurring.ToAccountId,
                    Amount = amount.Value,
                    Date = date,
                    Description = recurring.Description,
                    RecurringTransferId = recurring.Id,
                };
                _transferRepository.Add(transfer);
                generated.Add((recurring, month, transfer));
                done = month;
            }

            if (done is { } last)
            {
                recurring.LastGeneratedMonth = last;
            }
        }

        await _repository.SaveChangesAsync();
        await transaction.CommitAsync();

        // Built after saving: a new transfer only has its id then
        var items = generated
            .Select(g => new GeneratedRecurringTransferResponse(
                g.Recurring.Id, g.Recurring.Description, g.Month.Year, g.Month.Month, g.Transfer.Id, g.Transfer.Amount))
            .ToList();
        return new GenerateRecurringTransfersResponse(items.Count, items);
    }

    // Day of the month, or its last day when the month is shorter (31 -> 28 in February)
    private static DateOnly DayIn(DateOnly month, int day) =>
        new(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));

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
