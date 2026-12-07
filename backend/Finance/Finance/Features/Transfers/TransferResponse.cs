namespace Finance.Features.Transfers;

public record TransferResponse(
    Guid Id,
    Guid FromAccountId,
    Guid ToAccountId,
    decimal Amount, // always positive: it leaves FromAccount and arrives in ToAccount
    string Description,
    DateOnly Date,
    DateTime CreatedAt,
    Guid? InvoiceId // the invoice this transfer pays, if any
);
