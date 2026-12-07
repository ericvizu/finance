namespace Finance.Features.Invoices;

// How many invoices the generation created (0 when every card was already up to date)
public record GenerateInvoicesResponse(int Created);
