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

    public async Task<ExpenseResponse?> CreateAsync(CreateExpenseRequest request, Guid userId)
    {
        // Verify if the account exists and it belongs to the user
        var account = await _accountRepository.GetByIdAsync(request.AccountId, userId);
        if (account == null)
        {
            return null;
        }
        
        var expense = new Expense
        {
            UserId = userId,
            AccountId = request.AccountId,
            Amount = request.Amount,
            DateSpent = request.DateSpent,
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
        if (expense.AccountId != request.AccountId)
        {
            var newAccount = await _accountRepository.GetByIdAsync(request.AccountId, userId);
            if (newAccount is null)
            {
                throw new ArgumentException("Account not found.");
            }
        }
        
        expense.AccountId = request.AccountId;
        expense.Amount = request.Amount;
        expense.DateSpent = request.DateSpent;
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
            expense.Amount,
            expense.Description,
            expense.DateSpent,
            expense.CreatedAt
        );
    }
    
}