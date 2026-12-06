using Finance.DTOs;
using Finance.DTOs.User;
using Finance.Entities;
using Finance.Helpers;
using Finance.Interfaces;

namespace Finance.Services;

// User profile management; login and sessions live in AuthService
public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserResponse?> CreateAsync(CreateUserRequest request)
    {
        var email = EmailNormalizer.Normalize(request.Email);

        // Checks if user with that email already exists
        if (await _userRepository.ExistsByEmailAsync(email))
        {
            return null;
        }

        // Instantiates new user, using attributes from the DTO
        var user = new User
        {
            Name = request.Name,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
        };

        // Stages and commit changes to PostgreSQL
        _userRepository.Add(user);
        var success = await _userRepository.SaveChangesAsync();

        if (!success)
        {
            return null;
        }

        // If successful, returns the corresponding DTO
        return new UserResponse(
            user.Id,
            user.Name,
            user.Email,
            user.CreatedAt);
    }

    public async Task<UserResponse?> GetByIdAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user != null)
            return new UserResponse(
                user.Id,
                user.Name,
                user.Email,
                user.CreatedAt);
        return null;
    }

    public async Task<UserResponse?> UpdateByIdAsync(Guid id, UpdateUserRequest request)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return null;
        }
        user.Name = request.Name;
        user.UpdatedAt = DateTime.UtcNow;
        
        await _userRepository.SaveChangesAsync();
        return new UserResponse(
            user.Id,
            user.Name,
            user.Email,
            user.CreatedAt);
    }

    public async Task<bool> DeleteByIdAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return false;
        }
        _userRepository.Remove(user);
        await _userRepository.SaveChangesAsync();
        return true;
    }
}