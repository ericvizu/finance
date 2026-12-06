using Finance.DTOs.Auth;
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
    private readonly IGoogleTokenValidator _googleTokenValidator = Substitute.For<IGoogleTokenValidator>();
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
        _service = new AuthService(_userRepository, _refreshTokenRepository, _tokenService, _googleTokenValidator, configuration);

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
    public void GenerateAccessToken_IsUniqueEvenWithinTheSameSecond()
    {
        var first = _tokenService.GenerateAccessToken(_user).Token;
        var second = _tokenService.GenerateAccessToken(_user).Token;

        Assert.NotEqual(first, second);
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

    [Fact]
    public async Task GoogleLoginAsync_ReturnsNull_WhenTokenIsInvalid()
    {
        _googleTokenValidator.ValidateAsync("ruim").Returns((GoogleUser?)null);

        var result = await _service.GoogleLoginAsync("ruim");

        Assert.Null(result);
        _userRepository.DidNotReceive().Add(Arg.Any<User>());
        _refreshTokenRepository.DidNotReceive().Add(Arg.Any<RefreshToken>());
    }

    [Fact]
    public async Task GoogleLoginAsync_SignsInExistingUser_MatchingTheNormalizedEmail()
    {
        _googleTokenValidator.ValidateAsync("ok").Returns(new GoogleUser("sub-1", "Teste@Gmail.com", "Outro Nome"));
        RefreshToken? stored = null;
        _refreshTokenRepository.Add(Arg.Do<RefreshToken>(r => stored = r));

        var result = await _service.GoogleLoginAsync("ok");

        Assert.NotNull(result);
        Assert.False(string.IsNullOrEmpty(result.AccessToken));
        Assert.Equal(_user.Id, stored?.UserId);
        // Existing user: nothing created and the name is kept
        _userRepository.DidNotReceive().Add(Arg.Any<User>());
        Assert.Equal("Teste", _user.Name);
        await _refreshTokenRepository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task GoogleLoginAsync_CreatesUser_OnFirstSignIn()
    {
        _googleTokenValidator.ValidateAsync("novo").Returns(new GoogleUser("sub-2", "Nova.Pessoa@Gmail.com", "Nova Pessoa"));
        User? created = null;
        _userRepository.Add(Arg.Do<User>(u => created = u));
        _userRepository.SaveChangesAsync().Returns(true);

        var result = await _service.GoogleLoginAsync("novo");

        Assert.NotNull(result);
        Assert.NotNull(created);
        Assert.Equal("nova.pessoa@gmail.com", created.Email);
        Assert.Equal("Nova Pessoa", created.Name);
        // Random password: e-mail/password login can't be guessed for a Google-only account
        Assert.StartsWith("$2", created.PasswordHash);
        Assert.False(BCrypt.Net.BCrypt.Verify("", created.PasswordHash));
        await _userRepository.Received(1).SaveChangesAsync();
        _refreshTokenRepository.Received(1).Add(Arg.Is<RefreshToken>(r => r.UserId == created.Id));
    }

    [Fact]
    public async Task GoogleLoginAsync_UsesTheEmailName_WhenGoogleHasNoName()
    {
        _googleTokenValidator.ValidateAsync("semnome").Returns(new GoogleUser("sub-3", "fulano@gmail.com", " "));
        User? created = null;
        _userRepository.Add(Arg.Do<User>(u => created = u));
        _userRepository.SaveChangesAsync().Returns(true);

        await _service.GoogleLoginAsync("semnome");

        Assert.Equal("fulano", created?.Name);
    }

    [Fact]
    public async Task GoogleLoginAsync_Throws_WhenTheUserCannotBeSaved()
    {
        _googleTokenValidator.ValidateAsync("falha").Returns(new GoogleUser("sub-4", "falha@gmail.com", "Falha"));
        _userRepository.SaveChangesAsync().Returns(false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.GoogleLoginAsync("falha"));
        _refreshTokenRepository.DidNotReceive().Add(Arg.Any<RefreshToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task RefreshAsync_Throws_WhenTokenIsMissing(string? token)
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.RefreshAsync(token));
    }

    [Fact]
    public async Task RefreshAsync_Throws_WhenTokenIsUnknown()
    {
        _refreshTokenRepository.GetByHashAsync(Arg.Any<string>()).Returns((RefreshToken?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.RefreshAsync("desconhecido"));
    }

    [Fact]
    public async Task RefreshAsync_Throws_WhenTokenIsExpired()
    {
        StoreToken("expirado", expiresAt: DateTime.UtcNow.AddMinutes(-1));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.RefreshAsync("expirado"));
        _refreshTokenRepository.DidNotReceive().Add(Arg.Any<RefreshToken>());
    }

    [Fact]
    public async Task RefreshAsync_RevokesAllSessions_WhenRevokedTokenIsReused()
    {
        StoreToken("usado", expiresAt: DateTime.UtcNow.AddDays(1), revokedAt: DateTime.UtcNow.AddMinutes(-5));
        var otherSession = new RefreshToken { Id = Guid.NewGuid(), UserId = _user.Id, ExpiresAt = DateTime.UtcNow.AddDays(3) };
        _refreshTokenRepository.GetActiveByUserIdAsync(_user.Id, Arg.Any<DateTime>()).Returns(new[] { otherSession });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.RefreshAsync("usado"));

        Assert.NotNull(otherSession.RevokedAt);
        await _refreshTokenRepository.Received(1).SaveChangesAsync();
        _refreshTokenRepository.DidNotReceive().Add(Arg.Any<RefreshToken>());
    }

    [Fact]
    public async Task RefreshAsync_RotatesTheToken()
    {
        var old = StoreToken("valido", expiresAt: DateTime.UtcNow.AddDays(1));
        RefreshToken? created = null;
        _refreshTokenRepository.Add(Arg.Do<RefreshToken>(r => created = r));

        var result = await _service.RefreshAsync("valido");

        Assert.NotEqual("valido", result.RefreshToken);
        Assert.NotNull(created);
        Assert.NotNull(old.RevokedAt);
        Assert.Equal(created.Id, old.ReplacedByTokenId);
        Assert.Equal(_tokenService.HashToken(result.RefreshToken), created.TokenHash);
    }

    [Fact]
    public async Task LogoutAsync_RevokesTheToken()
    {
        var token = StoreToken("sessao", expiresAt: DateTime.UtcNow.AddDays(1));

        await _service.LogoutAsync("sessao");

        Assert.NotNull(token.RevokedAt);
        await _refreshTokenRepository.Received(1).SaveChangesAsync();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("desconhecido")]
    public async Task LogoutAsync_DoesNothing_WhenTokenIsMissingOrUnknown(string? token)
    {
        _refreshTokenRepository.GetByHashAsync(Arg.Any<string>()).Returns((RefreshToken?)null);

        await _service.LogoutAsync(token);

        await _refreshTokenRepository.DidNotReceive().SaveChangesAsync();
    }

    private RefreshToken StoreToken(string raw, DateTime expiresAt, DateTime? revokedAt = null)
    {
        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = _user.Id,
            User = _user,
            TokenHash = _tokenService.HashToken(raw),
            ExpiresAt = expiresAt,
            RevokedAt = revokedAt
        };
        _refreshTokenRepository.GetByHashAsync(token.TokenHash).Returns(token);
        return token;
    }
}
