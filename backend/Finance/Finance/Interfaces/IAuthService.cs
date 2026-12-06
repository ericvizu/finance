using Finance.DTOs.Auth;

namespace Finance.Interfaces;

public interface IAuthService
{
    // Null when the email/password combination is invalid
    Task<AuthResult?> LoginAsync(string email, string password);

    // Signs in with a Google ID token: finds the user by the verified e-mail or creates one.
    // Null when the token is invalid; ServiceUnavailableException when Google login isn't configured
    Task<AuthResult?> GoogleLoginAsync(string idToken);

    // Throws UnauthorizedAccessException when the token is missing, unknown, expired or reused
    Task<AuthResult> RefreshAsync(string? rawRefreshToken);

    // Revokes the refresh token; does nothing if it's missing or already revoked
    Task LogoutAsync(string? rawRefreshToken);
}
