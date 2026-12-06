using Finance.DTOs.Auth;
using Finance.Exceptions;
using Finance.Interfaces;
using Google.Apis.Auth;

namespace Finance.Services;

// Validates the ID token the frontend receives from "Sign in with Google": signature (Google's public keys),
// issuer, expiration and audience (it must have been issued to our OAuth Client ID)
public class GoogleTokenValidator : IGoogleTokenValidator
{
    private readonly IConfiguration _configuration;

    public GoogleTokenValidator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<GoogleUser?> ValidateAsync(string idToken)
    {
        var clientId = _configuration["Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new ServiceUnavailableException(
                "Google login is not configured. Set Google:ClientId with user-secrets or the Google__ClientId environment variable.");
        }

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(idToken, new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [clientId]
            });
        }
        // Garbage that isn't even a JWT fails while decoding (bad base64 / JSON) instead of InvalidJwtException
        catch (Exception e) when (e is InvalidJwtException or FormatException or ArgumentException
                                      or Newtonsoft.Json.JsonException)
        {
            return null;
        }

        // The user is found by e-mail, so only an e-mail Google has verified can be trusted
        if (!payload.EmailVerified || string.IsNullOrWhiteSpace(payload.Email))
        {
            return null;
        }

        return new GoogleUser(payload.Subject, payload.Email, payload.Name ?? string.Empty);
    }
}
