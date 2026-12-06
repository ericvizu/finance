using Finance.DTOs.Expense;
using Finance.Entities;
using Finance.Exceptions;
using Finance.Interfaces;

namespace Finance.Services;

public class ExpenseService : IExpenseService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly IAccountRepository _accountRepository;

    public ExpenseService(
        IExpenseRepository expenseRepository, 
        IAccountRepository accountRepository)
    {
        _expenseRepository = expenseRepository;
        _accountRepository = accountRepository;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<ExpenseResponse?> CreateAsync(CreateExpenseRequest request, Guid userId)
    {
        // Verify if the account exists and it belongs to the user
        var account = await _accountRepository.GetByIdAsync(request.AccountId!.Value, userId);
        if (account == null)
        {
            return null;
        }
        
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

    public async Task<IEnumerable<ExpenseResponse>> GetAllByUserIdAsync(Guid userId)
    {
        var expenses = await _expenseRepository.GetAllByUserIdAsync(userId);
        return expenses.Select(MapToResponse);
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
            var newAccount = await _accountRepository.GetByIdAsync(request.AccountId!.Value, userId);
            if (newAccount is null)
            {
                throw new ArgumentException("Account not found.");
            }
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