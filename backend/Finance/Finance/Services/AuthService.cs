using Finance.DTOs.Auth;
using Finance.Entities;
using Finance.Helpers;
using Finance.Interfaces;

namespace Finance.Services;

// Login and session (refresh token) handling
public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ITokenService _tokenService;
    private readonly IConfiguration _configuration;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        ITokenService tokenService,
        IConfiguration configuration)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _tokenService = tokenService;
        _configuration = configuration;
    }

    public async Task<AuthResult?> LoginAsync(string email, string password)
    {
        var user = await _userRepository.GetByEmailAsync(EmailNormalizer.Normalize(email));
        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            return null;
        }

        var result = IssueTokens(user, out var refreshToken);
        _refreshTokenRepository.Add(refreshToken);
        await _refreshTokenRepository.SaveChangesAsync();
        return result;
    }

    // Exchanges a valid refresh token for a new pair (rotation): the old one is revoked and
    // points to its replacement. Any failure -> UnauthorizedAccessException -> 401
    public async Task<AuthResult> RefreshAsync(string? rawRefreshToken)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            throw new UnauthorizedAccessException("Refresh token is missing.");
        }

        var stored = await _refreshTokenRepository.GetByHashAsync(_tokenService.HashToken(rawRefreshToken))
            ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        var now = DateTime.UtcNow;

        // A revoked token being used again means it was copied (stolen) or replayed:
        // revoke every active session of the user, forcing a new login everywhere
        if (stored.RevokedAt != null)
        {
            var activeTokens = await _refreshTokenRepository.GetActiveByUserIdAsync(stored.UserId, now);
            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
            }
            await _refreshTokenRepository.SaveChangesAsync();
            throw new UnauthorizedAccessException("Refresh token reuse detected. All sessions were revoked.");
        }

        if (stored.ExpiresAt <= now)
        {
            throw new UnauthorizedAccessException("Refresh token expired.");
        }

        var result = IssueTokens(stored.User, out var newToken);
        stored.RevokedAt = now;
        stored.ReplacedByTokenId = newToken.Id;
        _refreshTokenRepository.Add(newToken);
        await _refreshTokenRepository.SaveChangesAsync();
        return result;
    }

    // Ends the session: the refresh token can't be used anymore.
    // Idempotent: a missing/unknown/already revoked token is simply ignored
    public async Task LogoutAsync(string? rawRefreshToken)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return;
        }

        var stored = await _refreshTokenRepository.GetByHashAsync(_tokenService.HashToken(rawRefreshToken));
        if (stored == null || stored.RevokedAt != null)
        {
            return;
        }

        stored.RevokedAt = DateTime.UtcNow;
        await _refreshTokenRepository.SaveChangesAsync();
    }

    // Creates a new access token + refresh token pair; the caller decides when to save
    private AuthResult IssueTokens(User user, out RefreshToken refreshToken)
    {
        var (accessToken, accessExpiresAt) = _tokenService.GenerateAccessToken(user);

        var rawRefreshToken = _tokenService.GenerateRefreshToken();
        var refreshExpiresAt = DateTime.UtcNow.AddDays(RefreshTokenLifetimeInDays());

        refreshToken = new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TokenHash = _tokenService.HashToken(rawRefreshToken),
            ExpiresAt = refreshExpiresAt
        };

        return new AuthResult(accessToken, accessExpiresAt, rawRefreshToken, refreshExpiresAt);
    }

    private double RefreshTokenLifetimeInDays()
    {
        return double.Parse(_configuration["JwtSettings:RefreshTokenExpirationInDays"] ?? "7");
    }
}
