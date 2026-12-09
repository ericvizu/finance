using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Transactions;

// Expenses, incomes and transfers in one list (read only; create and edit through api/expense, api/income and api/transfer)
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TransactionController : BaseApiController
{
    private readonly ITransactionService _transactionService;

    public TransactionController(ITransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    // Optional filters: ?type=Expense&from=2026-01-01&to=2026-01-31&accountId=...&categoryId=...&search=coca
    // (a group in categoryId also brings its subcategories; search looks at the descriptions, items included). Pagination: &page=1&pageSize=20 (max 100)
    // Newest first; 'from' later than 'to' -> 400 via GlobalExceptionHandler
    [HttpGet]
    public async Task<ActionResult<PagedResponse<TransactionResponse>>> GetAll(
        [FromQuery] TransactionListFilter filter, [FromQuery] PaginationQuery pagination)
    {
        var result = await _transactionService.GetAllByUserIdAsync(GetUserId(), filter, pagination);
        return Ok(result);
    }

    // The sum of what the same filters bring, across all pages (e.g. accountId of a person: how much is owed)
    [HttpGet("total")]
    public async Task<ActionResult<TransactionTotalResponse>> GetTotal([FromQuery] TransactionListFilter filter)
    {
        return Ok(await _transactionService.GetTotalByUserIdAsync(GetUserId(), filter));
    }
}
