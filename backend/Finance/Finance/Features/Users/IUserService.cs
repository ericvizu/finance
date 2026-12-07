using Finance.DTOs;

namespace Finance.Features.Users;

public interface IUserService
{
    Task<UserResponse?> CreateAsync(CreateUserRequest request);
    Task<UserResponse?> GetByIdAsync(Guid id);
    Task<UserResponse?> UpdateByIdAsync(Guid id, UpdateUserRequest request);
    Task<bool> DeleteByIdAsync(Guid id);
}