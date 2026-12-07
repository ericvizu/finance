using Finance.Entities;

namespace Finance.Features.Users;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByEmailAsync(string email);
    void Add(User user);
    Task<bool> ExistsByEmailAsync(string email);
    void Remove(User user);
    
    Task<bool> SaveChangesAsync();
}