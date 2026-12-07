namespace Finance.Features.Users;

// Public profile data returned by the API
// Omits sensitive data, like password
public record UserResponse(
    Guid Id,
    string Name,
    string Email,
    DateTime CreatedAt
);