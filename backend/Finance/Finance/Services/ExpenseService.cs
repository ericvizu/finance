using Finance.DTOs.Expense;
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
        throw new NotImplementedException();
    }

    public async Task<IEnumerable<ExpenseResponse>> GetAllByUserIdAsync(Guid userId)
    {
        throw new NotImplementedException();
    }

    public async Task<ExpenseResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        throw new NotImplementedException();
    }

    public async Task<IEnumerable<ExpenseResponse>> GetAllByAccountAsync(Guid accountId, Guid userId)
    {
        throw new NotImplementedException();
    }

    public async Task<ExpenseResponse?> UpdateByIdAsync(Guid id, UpdateExpenseRequest request, Guid userId)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        throw new NotImplementedException();
    }
}