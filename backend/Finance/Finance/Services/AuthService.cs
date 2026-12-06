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
