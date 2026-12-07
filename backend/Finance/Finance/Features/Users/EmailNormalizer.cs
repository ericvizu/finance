namespace Finance.Features.Users;

public static class EmailNormalizer
{
    // Emails are stored in lowercase, so "A@x.com" and "a@x.com" are the same user
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
