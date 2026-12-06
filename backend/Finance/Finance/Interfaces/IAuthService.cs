using Finance.DTOs.Auth;

namespace Finance.Interfaces;

public interface IAuthService
{
    // Null when the email/password combination is invalid
    Task<AuthResult?> LoginAsync(string email, string password);
}
