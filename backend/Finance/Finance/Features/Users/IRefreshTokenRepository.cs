using Finance.Entities;

namespace Finance.Features.Users;

public interface IRefreshTokenRepository
{
    // Includes the User, needed to issue the new access token
    Task<RefreshToken?> GetByHashAsync(string tokenHash);
    Task<IEnumerable<RefreshToken>> GetActiveByUserIdAsync(Guid userId, DateTime now);
    void Add(RefreshToken refreshToken);

    Task<bool> SaveChangesAsync();
}
