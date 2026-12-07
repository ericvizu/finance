using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.CreditCards;

// Limit, due day and closing estimate of the cards, by the id of their account
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CreditCardController : BaseApiController
{
    private readonly ICreditCardService _creditCardService;

    public CreditCardController(ICreditCardService creditCardService)
    {
        _creditCardService = creditCardService;
    }

    // Every card with settings, with the estimated dates of the invoice open today
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CreditCardResponse>>> GetAll()
    {
        return Ok(await _creditCardService.GetAllAsync(GetUserId()));
    }

    // 404 when the account isn't the user's or has no settings yet
    [HttpGet("{accountId:guid}")]
    public async Task<ActionResult<CreditCardResponse>> GetByAccountId(Guid accountId)
    {
        var result = await _creditCardService.GetByAccountIdAsync(accountId, GetUserId());
        if (result is null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    // Creates or replaces the settings. Unknown account -> 404 and account not of type CreditCard -> 400,
    // both via GlobalExceptionHandler
    [HttpPut("{accountId:guid}")]
    public async Task<ActionResult<CreditCardResponse>> Save(Guid accountId, [FromBody] SaveCreditCardRequest request)
    {
        return Ok(await _creditCardService.SaveAsync(accountId, request, GetUserId()));
    }

    [HttpDelete("{accountId:guid}")]
    public async Task<ActionResult> Delete(Guid accountId)
    {
        var success = await _creditCardService.DeleteAsync(accountId, GetUserId());
        if (!success)
        {
            return NotFound();
        }
        return NoContent();
    }
}
