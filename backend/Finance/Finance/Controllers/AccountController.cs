using Finance.DTOs.Account;
using Finance.Enums;
using Finance.Interfaces;
using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AccountController : BaseApiController
{
    private readonly IAccountService _accountService;

    public AccountController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpPost]
    public async Task<ActionResult<AccountResponse>> Register([FromBody] CreateAccountRequest request)
    {
        var userId = GetUserId();
        var result = await _accountService.CreateAsync(request,  userId);
        if (result == null)
        {
            return Conflict("Account with this name already exists.");
        }
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AccountResponse>> GetById(Guid id)
    {
        var userId = GetUserId();
        var result = await _accountService.GetByIdAsync(id, userId);
        if (result == null)
        {
            return  NotFound();
        }
        return Ok(result);
    }

    // GET api/account?type=CreditCard filters by type; without it, returns all
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AccountResponse>>> GetAll([FromQuery] AccountType? type)
    {
        var userId = GetUserId();
        var result = await _accountService.GetAllByUserIdAsync(userId, type);
        return Ok(result);
    }

    // Current balance: initial balance + incomes - expenses
    [HttpGet("{id:guid}/balance")]
    public async Task<ActionResult<AccountBalanceResponse>> GetBalance(Guid id)
    {
        var result = await _accountService.GetBalanceAsync(id, GetUserId());
        if (result == null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AccountResponse>> Update(Guid id, [FromBody] UpdateAccountRequest request)
    {
        var userId = GetUserId();
        var result = await _accountService.UpdateByIdAsync(id, request,  userId);
        if (result == null)
        {
            return  NotFound();
        }
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var userId = GetUserId();
        var result = await _accountService.DeleteByIdAsync(id, userId);
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }
    
}