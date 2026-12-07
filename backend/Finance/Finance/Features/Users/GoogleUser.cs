namespace Finance.Features.Users;

// What the API trusts from a validated Google ID token: the Google account id and its verified e-mail
public record GoogleUser(string Subject, string Email, string Name);
