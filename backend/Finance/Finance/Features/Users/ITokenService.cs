using Finance.Entities;

namespace Finance.Features.Users;

public interface ITokenService
{
    // Short-lived JWT sent in the Authorization header
    (string Token, DateTime ExpiresAt) GenerateAccessToken(User user);

    // Random opaque value; only its hash is stored
    string GenerateRefreshToken();
    string HashToken(string token);
}
