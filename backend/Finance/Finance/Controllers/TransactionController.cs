using Finance.DTOs.Common;
using Finance.DTOs.Transaction;
using Finance.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;

// Expenses and incomes in one list (read only; create and edit through api/expense and api/income)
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

    // Optional filters: ?type=Expense&from=2026-01-01&to=2026-01-31&accountId=...&categoryId=...
    // (a group in categoryId also brings its subcategories). Pagination: &page=1&pageSize=20 (max 100)
    // Newest first; 'from' later than 'to' -> 400 via GlobalExceptionHandler
    [HttpGet]
    public async Task<ActionResult<PagedResponse<TransactionResponse>>> GetAll(
        [FromQuery] TransactionListFilter filter, [FromQuery] PaginationQuery pagination)
    {
        var result = await _transactionService.GetAllByUserIdAsync(GetUserId(), filter, pagination);
        return Ok(result);
    }
}
