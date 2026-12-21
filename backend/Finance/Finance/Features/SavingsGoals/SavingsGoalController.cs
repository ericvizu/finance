using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.SavingsGoals;

// Cofrinhos: the goal of an account, by the id of the account (like the credit card settings)
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SavingsGoalController : BaseApiController
{
    private readonly ISavingsGoalService _service;

    public SavingsGoalController(ISavingsGoalService service)
    {
        _service = service;
    }

    // Every goal with its progress, by account name
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SavingsGoalResponse>>> GetAll()
    {
        return Ok(await _service.GetAllAsync(GetUserId()));
    }

    // 404 when the account isn't the user's or has no goal
    [HttpGet("{accountId:guid}")]
    public async Task<ActionResult<SavingsGoalResponse>> GetByAccountId(Guid accountId)
    {
        var result = await _service.GetByAccountIdAsync(accountId, GetUserId());
        if (result is null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    // Creates the cofrinho or replaces its goal (no target amount = just saving). Unknown account -> 404; not a Bank
    // or Cash account, invalid amount, a target date without an amount or in a past month -> 400
    [HttpPut("{accountId:guid}")]
    public async Task<ActionResult<SavingsGoalResponse>> Save(Guid accountId, [FromBody] SaveSavingsGoalRequest request)
    {
        return Ok(await _service.SaveAsync(accountId, request, GetUserId()));
    }

    // Guardar or Tirar: a transfer with another account of the user or, without one, with "Fora do app". Not a
    // cofrinho -> 404; taking out more than it has, or an invalid account -> 400
    [HttpPost("{accountId:guid}/movement")]
    public async Task<ActionResult<SavingsGoalResponse>> Move(Guid accountId, [FromBody] SavingsMovementRequest request)
    {
        return Ok(await _service.MoveAsync(accountId, request, GetUserId()));
    }

    // Takes the account out of the cofrinhos: the account and its money stay
    [HttpDelete("{accountId:guid}")]
    public async Task<ActionResult> Delete(Guid accountId)
    {
        var success = await _service.DeleteAsync(accountId, GetUserId());
        if (!success)
        {
            return NotFound();
        }
        return NoContent();
    }
}
