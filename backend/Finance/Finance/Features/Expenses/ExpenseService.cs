using System.Globalization;
using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Tags;
using Finance.Shared;

namespace Finance.Features.Expenses;

public class ExpenseService : IExpenseService
{
    // A split needs at least two parts; more than 20 is surely a mistake
    public const int MinItems = 2;
    public const int MaxItems = 20;

    private readonly IExpenseRepository _expenseRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ITagRepository _tagRepository;

    public ExpenseService(
        IExpenseRepository expenseRepository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        ITagRepository tagRepository)
    {
        _expenseRepository = expenseRepository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _tagRepository = tagRepository;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<ExpenseResponse> CreateAsync(CreateExpenseRequest request, Guid userId)
    {
        // Invalid account or category -> ArgumentException -> 400 via GlobalExceptionHandler
        await EnsureAccountBelongsToUserAsync(request.AccountId!.Value, userId);
        await EnsureValidCategoryAsync(request.CategoryId, userId);
        await EnsureValidTagAsync(request.TagId, userId);
        var items = await PrepareItemsAsync(request.Items ?? [], request.Amount!.Value, request.CategoryId, userId);
        EnsureNoTagWithItems(request.TagId, items.Count);
        EnsureNoQuantityWithItems(request.Quantity, items.Count);

        var expense = new Expense
        {
            UserId = userId,
            AccountId = request.AccountId!.Value,
            CategoryId = request.CategoryId,
            TagId = request.TagId,
            Amount = request.Amount!.Value,
            Quantity = request.Quantity ?? 1,
            Date = request.Date!.Value,
            Description = request.Description,
            Items = items,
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
        EnsureNotAnInstallment(expense);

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

        if (expense.TagId != request.TagId)
        {
            await EnsureValidTagAsync(request.TagId, userId);
        }

        if (request.Items != null)
        {
            // The list replaces the current items ([] turns it back into a regular expense)
            var items = await PrepareItemsAsync(request.Items, request.Amount!.Value, request.CategoryId, userId);
            expense.Items.Clear();
            _expenseRepository.AddItems(items);
            foreach (var item in items)
            {
                expense.Items.Add(item);
            }
        }
        else if (expense.Items.Count > 0)
        {
            // Items kept: they must still match the (possibly new) amount, and the expense stays without category
            EnsureItemsMatch(expense.Items.Sum(i => i.Amount), request.Amount!.Value, request.CategoryId);
        }

        EnsureNoTagWithItems(request.TagId, expense.Items.Count);
        EnsureNoQuantityWithItems(request.Quantity, expense.Items.Count);

        var refunded = expense.Refunds.Sum(r => r.Amount);
        if (request.Amount!.Value < refunded)
        {
            throw new ArgumentException(string.Format(CultureInfo.InvariantCulture,
                "The amount can't be lower than what was already refunded ({0:0.00}).", refunded));
        }

        expense.AccountId = request.AccountId!.Value;
        expense.CategoryId = request.CategoryId;
        expense.TagId = request.TagId;
        expense.Amount = request.Amount!.Value;
        expense.Quantity = request.Quantity ?? 1;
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
        EnsureNotAnInstallment(expense);

        _expenseRepository.Remove(expense);
        return await  _expenseRepository.SaveChangesAsync();
    }

    // The purchase keeps its installments in step (values, dates, numbers): changing one here would break them
    private static void EnsureNotAnInstallment(Expense expense)
    {
        if (expense.InstallmentId is not null)
        {
            throw new ConflictException("This expense is an installment of a purchase; change the purchase instead.");
        }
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

    // Items of a mixed purchase: 2 to 20, each with an expense category of the user, adding up
    // exactly to the amount; the expense itself then has no category (the items carry them)
    private async Task<List<ExpenseItem>> PrepareItemsAsync(
        IReadOnlyList<ExpenseItemRequest> items, decimal amount, Guid? categoryId, Guid userId)
    {
        if (items.Count == 0)
        {
            return [];
        }

        if (items.Count < MinItems)
        {
            throw new ArgumentException($"An expense split needs at least {MinItems} items.");
        }

        if (items.Count > MaxItems)
        {
            throw new ArgumentException($"An expense can have at most {MaxItems} items.");
        }

        EnsureItemsMatch(items.Sum(i => i.Amount!.Value), amount, categoryId);

        // [Required] guarantees every item has a category
        foreach (var itemCategoryId in items.Select(i => i.CategoryId!.Value).Distinct())
        {
            await EnsureValidCategoryAsync(itemCategoryId, userId);
        }

        foreach (var itemTagId in items.Select(i => i.TagId).Distinct())
        {
            await EnsureValidTagAsync(itemTagId, userId);
        }

        // Ids are set here, not by the database: EF Core sorts batched inserts by key, so ids made by
        // uuidv7() would not follow the entry order. Sorted v7 ids keep MapToResponse's order by id right
        var ids = items.Select(_ => Guid.CreateVersion7()).Order().ToList();

        return items.Select((i, index) => new ExpenseItem
        {
            Id = ids[index],
            CategoryId = i.CategoryId,
            TagId = i.TagId,
            Amount = i.Amount!.Value,
            Quantity = i.Quantity ?? 1,
            Description = string.IsNullOrWhiteSpace(i.Description) ? null : i.Description.Trim()
        }).ToList();
    }

    // The tag is optional, but when informed it must be one of the user's
    private async Task EnsureValidTagAsync(Guid? tagId, Guid userId)
    {
        if (tagId is not null && await _tagRepository.GetByIdAsync(tagId.Value, userId) is null)
        {
            throw new ArgumentException("Tag not found.");
        }
    }

    // On a mixed purchase each item has its own tag (Coca + pão de queijo): the expense itself has none
    private static void EnsureNoTagWithItems(Guid? tagId, int itemCount)
    {
        if (tagId is not null && itemCount > 0)
        {
            throw new ArgumentException("An expense with items can't have its own tag; each item has one.");
        }
    }

    // Same for the quantity: on a mixed purchase each item says how many (2 Cocas + 3 pães de queijo)
    private static void EnsureNoQuantityWithItems(int? quantity, int itemCount)
    {
        if (quantity is > 1 && itemCount > 0)
        {
            throw new ArgumentException("An expense with items can't have its own quantity; each item has one.");
        }
    }

    private static void EnsureItemsMatch(decimal itemsTotal, decimal amount, Guid? categoryId)
    {
        if (categoryId != null)
        {
            throw new ArgumentException("An expense with items can't have its own category; each item has one.");
        }

        if (itemsTotal != amount)
        {
            throw new ArgumentException(string.Format(CultureInfo.InvariantCulture,
                "Items must add up to the expense amount ({0:0.00}); they add up to {1:0.00}.", amount, itemsTotal));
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
            expense.CreatedAt,
            // UUID v7 ids grow with time: ordering by id keeps the items in the order they were entered
            expense.Items
                .OrderBy(i => i.Id)
                .Select(i => new ExpenseItemResponse(i.Id, i.CategoryId, i.Amount, i.Description, i.TagId, i.Quantity))
                .ToList(),
            expense.InstallmentId,
            expense.InstallmentNumber,
            expense.Installment?.Count,
            expense.Refunds.Sum(r => r.Amount),
            expense.TagId,
            expense.Quantity
        );
    }

}
