using Finance.DTOs.Common;
using Finance.DTOs.Expense;
using Finance.Entities;
using Finance.Enums;
using Finance.Exceptions;
using Finance.Interfaces;

namespace Finance.Services;

public class ExpenseService : IExpenseService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;

    public ExpenseService(
        IExpenseRepository expenseRepository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository)
    {
        _expenseRepository = expenseRepository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<ExpenseResponse> CreateAsync(CreateExpenseRequest request, Guid userId)
    {
        // Invalid account or category -> ArgumentException -> 400 via GlobalExceptionHandler
        await EnsureAccountBelongsToUserAsync(request.AccountId!.Value, userId);
        await EnsureValidCategoryAsync(request.CategoryId, userId);

        var expense = new Expense
        {
            UserId = userId,
            AccountId = request.AccountId!.Value,
            CategoryId = request.CategoryId,
            Amount = request.Amount!.Value,
            Date = request.Date!.Value,
            Description = request.Description,
        };

        _expenseRepository.Add(expense);
        await _expenseRepository.SaveChangesAsync();
        return MapToResponse(expense);
    }

    public async Task<PagedResponse<ExpenseResponse>> GetAllByUserIdAsync(
        Guid userId, TransactionFilter filter, PaginationQuery pagination)
    {
        filter.Validate();
        var (items, totalCount) = await _expenseRepository.GetPagedByUserIdAsync(
            userId, filter, pagination.Page, pagination.PageSize);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pagination.PageSize);
        return new PagedResponse<ExpenseResponse>(
            items.Select(MapToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<ExpenseResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var expense = await _expenseRepository.GetByIdAsync(id, userId);
        return expense == null ? null : MapToResponse(expense);
    }

    public async Task<IEnumerable<ExpenseResponse>> GetAllByAccountAsync(Guid accountId, Guid userId)
    {
        var expenses = await _expenseRepository.GetByAccountIdAsync(accountId, userId);
        return expenses.Select(MapToResponse);
    }

    public async Task<ExpenseResponse> UpdateByIdAsync(Guid id, UpdateExpenseRequest request, Guid userId)
    {
        var expense = await _expenseRepository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Expense not found.");

        // If user is trying to change the expense for a different account
        // We need to validate if such account belongs to the same User
        if (expense.AccountId != request.AccountId!.Value)
        {
            await EnsureAccountBelongsToUserAsync(request.AccountId!.Value, userId);
        }

        if (expense.CategoryId != request.CategoryId)
        {
            await EnsureValidCategoryAsync(request.CategoryId, userId);
        }

        expense.AccountId = request.AccountId!.Value;
        expense.CategoryId = request.CategoryId;
        expense.Amount = request.Amount!.Value;
        expense.Date = request.Date!.Value;
        expense.Description = request.Description;
        expense.UpdatedAt = DateTime.UtcNow;

        await _expenseRepository.SaveChangesAsync();
        return MapToResponse(expense);
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var expense = await _expenseRepository.GetByIdAsync(id, userId);
        if (expense is null)
        {
            return false;
        }

        _expenseRepository.Remove(expense);
        return await  _expenseRepository.SaveChangesAsync();
    }

    private async Task EnsureAccountBelongsToUserAsync(Guid accountId, Guid userId)
    {
        var account = await _accountRepository.GetByIdAsync(accountId, userId);
        if (account is null)
        {
            throw new ArgumentException("Account not found.");
        }
    }

    // The category is optional, but when informed it must be the user's and of type Expense
    private async Task EnsureValidCategoryAsync(Guid? categoryId, Guid userId)
    {
        if (categoryId is null)
        {
            return;
        }

        var category = await _categoryRepository.GetByIdAsync(categoryId.Value, userId)
            ?? throw new ArgumentException("Category not found.");

        if (category.Type != CategoryType.Expense)
        {
            throw new ArgumentException("Category must be of type Expense.");
        }
    }

    private static ExpenseResponse MapToResponse(Expense expense)
    {
        return new ExpenseResponse(
            expense.Id,
            expense.AccountId,
            expense.CategoryId,
            expense.Amount,
            expense.Description,
            expense.Date,
            expense.CreatedAt
        );
    }

}
