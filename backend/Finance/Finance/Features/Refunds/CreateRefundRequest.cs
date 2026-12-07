using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Refunds;

// A refund (estorno / reembolso) of one expense. Only the expense is mandatory: the rest has defaults
public record CreateRefundRequest(
    [Required(ErrorMessage = "Expense ID is mandatory.")]
    Guid? ExpenseId,

    // Empty = what is left to refund (the whole expense, on the first refund)
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount = null,

    // Empty = today (Brasília); never before the expense
    DateOnly? Date = null,

    // Where the money came back; empty = the expense's account (on a credit card, it lowers the invoice)
    Guid? AccountId = null,

    // Empty = "Estorno: <expense description>"
    [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
    string? Description = null
);
