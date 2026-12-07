namespace Finance.Features.Users;

// Body of login/refresh responses; the refresh token goes in a cookie, never in the body
public record AuthResponse(
    string Token,
    DateTime ExpiresAt
);
