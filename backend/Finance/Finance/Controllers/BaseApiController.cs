using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;

// Shared helpers for every API controller
[ApiController]
public abstract class BaseApiController : ControllerBase
{
    // Reads the logged user id from the JWT; an invalid token becomes 401 via GlobalExceptionHandler
    protected Guid GetUserId()
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid token or unidentified user.");
        }
        return userId;
    }
}
