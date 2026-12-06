using Finance.DTOs.Auth;

namespace Finance.Interfaces;

public interface IAuthService
{
    // Null when the email/password combination is invalid
    Task<AuthResult?> LoginAsync(string email, string password);

    // Throws UnauthorizedAccessException when the token is missing, unknown, expired or reused
    Task<AuthResult> RefreshAsync(string? rawRefreshToken);
}
