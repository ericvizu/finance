using Finance.Entities;
using Finance.Interfaces;
using Finance.Services;
using Microsoft.Extensions.Configuration;
using NSubstitute;

namespace Finance.Tests.Services;

public class AuthServiceTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly TokenService _tokenService;
    private readonly AuthService _service;
    private readonly User _user;

    public AuthServiceTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:Secret"] = "test-secret-with-at-least-32-bytes-for-hmac-sha256!!",
                ["JwtSettings:Issuer"] = "FinanceAPI",
                ["JwtSettings:Audience"] = "FinanceUsers",
                ["JwtSettings:ExpirationInMinutes"] = "15",
                ["JwtSettings:RefreshTokenExpirationInDays"] = "7"
            })
            .Build();

        // Real TokenService: the tests also check the hashing and expirations it produces
        _tokenService = new TokenService(configuration);
        _service = new AuthService(_userRepository, _refreshTokenRepository, _tokenService, configuration);

        _user = new User
        {
            Id = Guid.NewGuid(),
            Name = "Teste",
            Email = "teste@gmail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("teste")
        };
        _userRepository.GetByEmailAsync("teste@gmail.com").Returns(_user);
    }

    [Fact]
    public async Task LoginAsync_ReturnsNull_WhenPasswordIsWrong()
    {
        var result = await _service.LoginAsync("teste@gmail.com", "errada");

        Assert.Null(result);
        _refreshTokenRepository.DidNotReceive().Add(Arg.Any<RefreshToken>());
    }

    [Fact]
    public async Task LoginAsync_ReturnsNull_WhenUserDoesNotExist()
    {
        var result = await _service.LoginAsync("ninguem@gmail.com", "teste");

        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_NormalizesEmail()
    {
        var result = await _service.LoginAsync("  TESTE@Gmail.com ", "teste");

        Assert.NotNull(result);
    }

    [Fact]
    public async Task LoginAsync_IssuesTokensAndStoresOnlyTheRefreshTokenHash()
    {
        RefreshToken? stored = null;
        _refreshTokenRepository.Add(Arg.Do<RefreshToken>(r => stored = r));

        var result = await _service.LoginAsync("teste@gmail.com", "teste");

        Assert.NotNull(result);
        Assert.False(string.IsNullOrEmpty(result.AccessToken));
        Assert.InRange(result.AccessTokenExpiresAt, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));
        Assert.InRange(result.RefreshTokenExpiresAt, DateTime.UtcNow.AddDays(6.9), DateTime.UtcNow.AddDays(7.1));

        Assert.NotNull(stored);
        Assert.Equal(_user.Id, stored.UserId);
        Assert.NotEqual(result.RefreshToken, stored.TokenHash);
        Assert.Equal(_tokenService.HashToken(result.RefreshToken), stored.TokenHash);
        await _refreshTokenRepository.Received(1).SaveChangesAsync();
    }
}
