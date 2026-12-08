using System.Globalization;
using Finance.Entities;
using Finance.Features.Accounts;
using Finance.Features.Expenses;
using Finance.Features.Incomes;
using Finance.Shared;

namespace Finance.Features.Refunds;

// Refunds (estornos / reembolsos): incomes linked to the expense they give money back for. They count where the
// money came back (account balance, credit card invoice) and deduct from the expense in the summaries
public class RefundService : IRefundService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly IIncomeRepository _incomeRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly TimeProvider _timeProvider;

    public RefundService(
        IExpenseRepository expenseRepository,
        IIncomeRepository incomeRepository,
        IAccountRepository accountRepository,
        TimeProvider timeProvider)
    {
        _expenseRepository = expenseRepository;
        _incomeRepository = incomeRepository;
        _accountRepository = accountRepository;
        _timeProvider = timeProvider;
    }

    // Defaults: what is left to refund, today (Brasília), the expense's account and "Estorno: <description>".
    // Unknown expense or account, more than what is left or a date before the expense -> 400; an installment or
    // an expense already fully refunded -> 409
    public async Task<RefundResponse> CreateAsync(CreateRefundRequest request, Guid userId)
    {
        var expense = await _expenseRepository.GetByIdAsync(request.ExpenseId!.Value, userId)
            ?? throw new ArgumentException("Expense not found.");

        if (expense.InstallmentId is not null)
        {
            throw new ConflictException("An installment can't be refunded; change the purchase instead.");
        }

        var remaining = Remaining(expense, null);
        if (remaining <= 0)
        {
            throw new ConflictException("This expense was already fully refunded.");
        }

        var refund = new Income
        {
            UserId = userId,
            RefundOfExpenseId = expense.Id,
            RefundOfExpense = expense,
        };
        await ApplyAsync(refund, expense, request.Amount ?? remaining, request.Date ?? BrasiliaClock.Today(_timeProvider),
            request.AccountId ?? expense.AccountId, request.Description, userId);

        expense.Refunds.Add(refund);
        _incomeRepository.Add(refund);
        await _incomeRepository.SaveChangesAsync();
        return MapToResponse(refund, expense);
    }

    public async Task<RefundResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var refund = await _incomeRepository.GetRefundByIdAsync(id, userId);
        return refund is null ? null : MapToResponse(refund, refund.RefundOfExpense!);
    }

    public async Task<IReadOnlyList<RefundResponse>?> GetByExpenseAsync(Guid expenseId, Guid userId)
    {
        var expense = await _expenseRepository.GetByIdAsync(expenseId, userId);
        return expense?.Refunds
            .OrderBy(r => r.Date)
            .ThenBy(r => r.CreatedAt)
            .Select(r => MapToResponse(r, expense))
            .ToList();
    }

    // The same rules as creating; the other refunds of the expense count, this one is replaced
    public async Task<RefundResponse> UpdateAsync(Guid id, UpdateRefundRequest request, Guid userId)
    {
        var refund = await _incomeRepository.GetRefundByIdAsync(id, userId)
            ?? throw new NotFoundException("Refund not found.");
        var expense = refund.RefundOfExpense!;

        await ApplyAsync(refund, expense, request.Amount!.Value, request.Date!.Value, request.AccountId!.Value,
            request.Description, userId);
        refund.UpdatedAt = DateTime.UtcNow;

        await _incomeRepository.SaveChangesAsync();
        return MapToResponse(refund, expense);
    }

    public async Task<bool> DeleteAsync(Guid id, Guid userId)
    {
        var refund = await _incomeRepository.GetRefundByIdAsync(id, userId);
        if (refund is null)
        {
            return false;
        }

        _incomeRepository.Remove(refund);
        return await _incomeRepository.SaveChangesAsync();
    }

    private async Task ApplyAsync(Income refund, Expense expense, decimal amount, DateOnly date, Guid accountId,
        string? description, Guid userId)
    {
        var remaining = Remaining(expense, refund);
        if (amount > remaining)
        {
            throw new ArgumentException(string.Format(CultureInfo.InvariantCulture,
                "The refund can't be more than what is left to refund ({0:0.00}).", remaining));
        }

        if (date < expense.Date)
        {
            throw new ArgumentException("A refund can't be dated before the expense.");
        }

        _ = await _accountRepository.GetByIdAsync(accountId, userId)
            ?? throw new ArgumentException("Account not found.");

        refund.Amount = amount;
        refund.Date = date;
        refund.AccountId = accountId;
        refund.CategoryId = null;
        refund.Description = string.IsNullOrWhiteSpace(description)
            ? (string.IsNullOrWhiteSpace(expense.Description) ? "Estorno" : $"Estorno: {expense.Description.Trim()}")
            : description.Trim();
    }

    // What of the expense can still be refunded, not counting the refund being changed
    private static decimal Remaining(Expense expense, Income? except) =>
        expense.Amount - expense.Refunds.Where(r => !ReferenceEquals(r, except) && r.Id != except?.Id).Sum(r => r.Amount);

    private static RefundResponse MapToResponse(Income refund, Expense expense) => new(
        refund.Id,
        expense.Id,
        expense.Description,
        expense.Amount,
        refund.AccountId,
        refund.Amount,
        refund.Date,
        refund.Description,
        expense.Amount - expense.Refunds.Sum(r => r.Amount),
        refund.CreatedAt);
}
