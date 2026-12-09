using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Invoices;
using Finance.Shared;

namespace Finance.Features.Installments;

public class InstallmentService : IInstallmentService
{
    private readonly IInstallmentRepository _repository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IInvoicePeriodService _invoicePeriodService;
    private readonly TimeProvider _timeProvider;

    public InstallmentService(
        IInstallmentRepository repository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        IInvoicePeriodService invoicePeriodService,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _invoicePeriodService = invoicePeriodService;
        _timeProvider = timeProvider;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<InstallmentResponse> CreateAsync(SaveInstallmentRequest request, Guid userId)
    {
        var (account, category) = await ValidateAsync(request, userId);
        var installment = new Installment { UserId = userId };
        Apply(installment, request, account, category, await DatesAsync(request, userId));

        _repository.Add(installment);
        await _repository.SaveChangesAsync();
        return MapToResponse(installment);
    }

    // The ones still running first, then the finished ones; the newest purchase first in each group
    public async Task<IReadOnlyList<InstallmentResponse>> GetAllAsync(Guid userId)
    {
        var installments = await _repository.GetAllByUserIdAsync(userId);
        return installments
            .Select(MapToResponse)
            .OrderBy(i => i.Remaining == 0)
            .ThenByDescending(i => i.FirstDate)
            .ThenByDescending(i => i.CreatedAt)
            .ToList();
    }

    public async Task<InstallmentResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var installment = await _repository.GetByIdAsync(id, userId);
        return installment is null ? null : MapToResponse(installment);
    }

    // Replaces the purchase and all its installments (they are made again from the new values)
    public async Task<InstallmentResponse> UpdateAsync(Guid id, SaveInstallmentRequest request, Guid userId)
    {
        var installment = await _repository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Installment not found.");
        var (account, category) = await ValidateAsync(request, userId);

        _repository.RemoveExpenses(installment.Expenses.ToList());
        Apply(installment, request, account, category, await DatesAsync(request, userId));
        installment.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync();
        return MapToResponse(installment);
    }

    // The installments go with the purchase
    public async Task<bool> DeleteAsync(Guid id, Guid userId)
    {
        var installment = await _repository.GetByIdAsync(id, userId);
        if (installment is null)
        {
            return false;
        }

        _repository.Remove(installment);
        return await _repository.SaveChangesAsync();
    }

    // The account must be the user's; the category is optional but, when informed, the user's and of type
    // Expense (the same rules as an expense). Invalid -> ArgumentException -> 400 via GlobalExceptionHandler
    private async Task<(Account Account, Category? Category)> ValidateAsync(SaveInstallmentRequest request, Guid userId)
    {
        var account = await _accountRepository.GetByIdAsync(request.AccountId!.Value, userId)
            ?? throw new ArgumentException("Account not found.");

        Category? category = null;
        if (request.CategoryId is { } categoryId)
        {
            category = await _categoryRepository.GetByIdAsync(categoryId, userId)
                ?? throw new ArgumentException("Category not found.");
            if (category.Type != CategoryType.Expense)
            {
                throw new ArgumentException("Category must be of type Expense.");
            }
        }

        return (account, category);
    }

    // On a card with due day and closing, one installment per invoice: the first on the purchase date and the
    // others on the first day of the following invoices (the real dates of the invoices already created, the
    // card's estimate beyond them). Null for any other account: one per month on the same day
    private async Task<IReadOnlyList<DateOnly>?> DatesAsync(SaveInstallmentRequest request, Guid userId)
    {
        var calendar = await _invoicePeriodService.GetCalendarAsync(userId);
        return calendar.InstallmentDates(request.AccountId!.Value, request.FirstDate!.Value, request.Count!.Value);
    }

    // Copies the values and makes the installments: expenses with the purchase's account, category and
    // description, each with its number
    private static void Apply(
        Installment installment, SaveInstallmentRequest request, Account account, Category? category,
        IReadOnlyList<DateOnly>? dates)
    {
        var description = request.Description?.Trim() ?? string.Empty;
        var plan = InstallmentPlan.Build(request.TotalAmount!.Value, request.Count!.Value, request.FirstDate!.Value, dates);

        installment.AccountId = account.Id;
        installment.Account = account;
        installment.CategoryId = category?.Id;
        installment.Category = category;
        installment.Description = description;
        installment.TotalAmount = plan.Sum(p => p.Amount); // what is really paid: installment x count
        installment.Count = request.Count!.Value;
        installment.FirstDate = request.FirstDate!.Value;
        installment.Expenses = plan.Select(p => new Expense
        {
            UserId = installment.UserId,
            AccountId = account.Id,
            CategoryId = category?.Id,
            Amount = p.Amount,
            Date = p.Date,
            Description = description,
            InstallmentNumber = p.Number,
        }).ToList();
    }

    // "Today" in Brasília: an installment dated today already counts as current
    private InstallmentResponse MapToResponse(Installment installment)
    {
        var today = BrasiliaClock.Today(_timeProvider);
        var items = installment.Expenses
            .OrderBy(e => e.InstallmentNumber)
            .Select(e => new InstallmentItemResponse(e.Id, e.InstallmentNumber ?? 0, e.Date, e.Amount))
            .ToList();
        var current = items.Where(i => i.Date <= today).ToList();

        return new InstallmentResponse(
            installment.Id,
            installment.AccountId,
            installment.Account.Name,
            installment.CategoryId,
            installment.Category?.Name,
            installment.Description,
            installment.TotalAmount,
            installment.Count,
            items.Count > 0 ? items[^1].Amount : 0,
            installment.FirstDate,
            items.Count > 0 ? items[^1].Date : installment.FirstDate,
            current.Count,
            current.Sum(i => i.Amount),
            items.Where(i => i.Date > today).Sum(i => i.Amount),
            installment.CreatedAt,
            items);
    }
}
