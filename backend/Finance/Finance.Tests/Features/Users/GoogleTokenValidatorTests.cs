using Finance.Features.Users;
using Finance.Shared;
using Microsoft.Extensions.Configuration;

namespace Finance.Tests.Features.Users;

public class GoogleTokenValidatorTests
{
    private static GoogleTokenValidator Create(string? clientId) => new(
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Google:ClientId"] = clientId })
            .Build());

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task ValidateAsync_Throws_WhenClientIdIsNotConfigured(string? clientId)
    {
        await Assert.ThrowsAsync<ServiceUnavailableException>(() => Create(clientId).ValidateAsync("token"));
    }

    [Theory]
    [InlineData("not-a-jwt")]
    [InlineData("aaa.bbb.ccc")]
    [InlineData("e30.e30.c2ln")]
    [InlineData("")]
    public async Task ValidateAsync_ReturnsNull_WhenTokenIsMalformed(string idToken)
    {
        var result = await Create("client-id.apps.googleusercontent.com").ValidateAsync(idToken);

        Assert.Null(result);
    }
}
