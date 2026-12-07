namespace Finance.Features.Users;

// Internal result of login/refresh: the controller returns the access token in the body
// and sends the refresh token only in an httpOnly cookie
public record AuthResult(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt
);
