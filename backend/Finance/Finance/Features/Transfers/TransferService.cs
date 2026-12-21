using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Shared;

namespace Finance.Features.Transfers;

public class TransferService : ITransferService
{
    private readonly ITransferRepository _transferRepository;
    private readonly IAccountRepository _accountRepository;

    public TransferService(ITransferRepository transferRepository, IAccountRepository accountRepository)
    {
        _transferRepository = transferRepository;
        _accountRepository = accountRepository;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<TransferResponse> CreateAsync(CreateTransferRequest request, Guid userId, Guid? invoiceId = null)
    {
        // Invalid accounts -> ArgumentException -> 400 via GlobalExceptionHandler
        await EnsureValidAccountsAsync(request.FromAccountId!.Value, request.ToAccountId!.Value, userId);

        var transfer = new Transfer
        {
            UserId = userId,
            FromAccountId = request.FromAccountId!.Value,
            ToAccountId = request.ToAccountId!.Value,
            Amount = request.Amount!.Value,
            Date = request.Date!.Value,
            Description = request.Description,
            InvoiceId = invoiceId,
        };

        _transferRepository.Add(transfer);
        await _transferRepository.SaveChangesAsync();
        return MapToResponse(transfer);
    }

    public async Task<PagedResponse<TransferResponse>> GetAllByUserIdAsync(
        Guid userId, TransferFilter filter, PaginationQuery pagination)
    {
        filter.Validate();
        var (items, totalCount) = await _transferRepository.GetPagedByUserIdAsync(
            userId, filter, pagination.Page, pagination.PageSize);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pagination.PageSize);
        return new PagedResponse<TransferResponse>(
            items.Select(MapToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<TransferResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var transfer = await _transferRepository.GetByIdAsync(id, userId);
        return transfer == null ? null : MapToResponse(transfer);
    }

    public async Task<TransferResponse> UpdateByIdAsync(Guid id, UpdateTransferRequest request, Guid userId)
    {
        var transfer = await _transferRepository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Transfer not found.");

        await EnsureValidAccountsAsync(request.FromAccountId!.Value, request.ToAccountId!.Value, userId);

        // A payment sent to another account no longer pays the card's invoice
        if (transfer.InvoiceId is not null && request.ToAccountId!.Value != transfer.ToAccountId)
        {
            transfer.InvoiceId = null;
        }

        transfer.FromAccountId = request.FromAccountId!.Value;
        transfer.ToAccountId = request.ToAccountId!.Value;
        transfer.Amount = request.Amount!.Value;
        transfer.Date = request.Date!.Value;
        transfer.Description = request.Description;
        transfer.UpdatedAt = DateTime.UtcNow;

        await _transferRepository.SaveChangesAsync();
        return MapToResponse(transfer);
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var transfer = await _transferRepository.GetByIdAsync(id, userId);
        if (transfer is null)
        {
            return false;
        }

        _transferRepository.Remove(transfer);
        return await _transferRepository.SaveChangesAsync();
    }

    // Both accounts must be the user's and different. With a person account on one side it is a settlement (the pix
    // to or from her): it zeroes what is pending with her and, like any transfer, is neither income nor expense.
    // Between two people it would not be your money moving, so it is not allowed
    private async Task EnsureValidAccountsAsync(Guid fromAccountId, Guid toAccountId, Guid userId)
    {
        if (fromAccountId == toAccountId)
        {
            throw new ArgumentException("Source and destination accounts must be different.");
        }

        var people = 0;
        var external = 0;
        foreach (var accountId in new[] { fromAccountId, toAccountId })
        {
            var account = await _accountRepository.GetByIdAsync(accountId, userId)
                ?? throw new ArgumentException("Account not found.");

            if (account.Type == AccountType.Person)
            {
                people++;
            }
            else if (account.Type == AccountType.External)
            {
                external++;
            }
        }

        if (people == 2)
        {
            throw new ArgumentException("A transfer can't be between two person accounts.");
        }
        // "Fora do app" is only the other side of money put in or taken out of an account of yours
        if (external > 0 && people > 0)
        {
            throw new ArgumentException("A transfer can't be between a person and money outside the app.");
        }
    }

    private static TransferResponse MapToResponse(Transfer transfer)
    {
        return new TransferResponse(
            transfer.Id,
            transfer.FromAccountId,
            transfer.ToAccountId,
            transfer.Amount,
            transfer.Description,
            transfer.Date,
            transfer.CreatedAt,
            transfer.InvoiceId
        );
    }
}
