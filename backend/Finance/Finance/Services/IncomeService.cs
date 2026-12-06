using Finance.DTOs.Common;
using Finance.DTOs.Income;
using Finance.Entities;
using Finance.Enums;
using Finance.Exceptions;
using Finance.Interfaces;

namespace Finance.Services;

public class IncomeService : IIncomeService
{
    private readonly IIncomeRepository _incomeRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;

    public IncomeService(
        IIncomeRepository incomeRepository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository)
    {
        _incomeRepository = incomeRepository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<IncomeResponse> CreateAsync(CreateIncomeRequest request, Guid userId)
    {
        // Invalid account or category -> ArgumentException -> 400 via GlobalExceptionHandler
        await EnsureAccountBelongsToUserAsync(request.AccountId!.Value, userId);
        await EnsureValidCategoryAsync(request.CategoryId, userId);

        var income = new Income
        {
            UserId = userId,
            AccountId = request.AccountId!.Value,
            CategoryId = request.CategoryId,
            Amount = request.Amount!.Value,
            Date = request.Date!.Value,
            Description = request.Description,
        };

        _incomeRepository.Add(income);
        await _incomeRepository.SaveChangesAsync();
        return MapToResponse(income);
    }

    public async Task<PagedResponse<IncomeResponse>> GetAllByUserIdAsync(
        Guid userId, TransactionFilter filter, PaginationQuery pagination)
    {
        filter.Validate();
        var (items, totalCount) = await _incomeRepository.GetPagedByUserIdAsync(
            userId, filter, pagination.Page, pagination.PageSize);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pagination.PageSize);
        return new PagedResponse<IncomeResponse>(
            items.Select(MapToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<IncomeResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var income = await _incomeRepository.GetByIdAsync(id, userId);
        return income == null ? null : MapToResponse(income);
    }

    public async Task<IEnumerable<IncomeResponse>> GetAllByAccountAsync(Guid accountId, Guid userId)
    {
        var incomes = await _incomeRepository.GetByAccountIdAsync(accountId, userId);
        return incomes.Select(MapToResponse);
    }

    public async Task<IncomeResponse> UpdateByIdAsync(Guid id, UpdateIncomeRequest request, Guid userId)
    {
        var income = await _incomeRepository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Income not found.");

        if (income.AccountId != request.AccountId!.Value)
        {
            await EnsureAccountBelongsToUserAsync(request.AccountId!.Value, userId);
        }

        if (income.CategoryId != request.CategoryId)
        {
            await EnsureValidCategoryAsync(request.CategoryId, userId);
        }

        income.AccountId = request.AccountId!.Value;
        income.CategoryId = request.CategoryId;
        income.Amount = request.Amount!.Value;
        income.Date = request.Date!.Value;
        income.Description = request.Description;
        income.UpdatedAt = DateTime.UtcNow;

        await _incomeRepository.SaveChangesAsync();
        return MapToResponse(income);
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var income = await _incomeRepository.GetByIdAsync(id, userId);
        if (income is null)
        {
            return false;
        }

        _incomeRepository.Remove(income);
        return await _incomeRepository.SaveChangesAsync();
    }

    private async Task EnsureAccountBelongsToUserAsync(Guid accountId, Guid userId)
    {
        var account = await _accountRepository.GetByIdAsync(accountId, userId);
        if (account is null)
        {
            throw new ArgumentException("Account not found.");
        }
    }

    // The category is optional, but when informed it must be the user's and of type Income
    private async Task EnsureValidCategoryAsync(Guid? categoryId, Guid userId)
    {
        if (categoryId is null)
        {
            return;
        }

        var category = await _categoryRepository.GetByIdAsync(categoryId.Value, userId)
            ?? throw new ArgumentException("Category not found.");

        if (category.Type != CategoryType.Income)
        {
            throw new ArgumentException("Category must be of type Income.");
        }
    }

    private static IncomeResponse MapToResponse(Income income)
    {
        return new IncomeResponse(
            income.Id,
            income.AccountId,
            income.CategoryId,
            income.Amount,
            income.Description,
            income.Date,
            income.CreatedAt
        );
    }
}
