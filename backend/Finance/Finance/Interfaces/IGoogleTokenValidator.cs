using Finance.DTOs.Auth;

namespace Finance.Interfaces;

public interface IGoogleTokenValidator
{
    // Null when the token is invalid, expired, for another app or the e-mail isn't verified.
    // Throws ServiceUnavailableException when Google:ClientId is not configured
    Task<GoogleUser?> ValidateAsync(string idToken);
}
