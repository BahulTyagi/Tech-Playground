using RedisCacheDemoApp.Models;

namespace RedisCacheDemoApp.Services;

public interface IUserService
{
    Task<User?> GetUserByIdAsync(int id);
    Task<User?> GetUserByEmailAsync(string email);
    Task<User> UpdateUserAsync(User user);
    Task InvalidateUserCacheAsync(int id);
    Task<List<User>> GetActiveUsersAsync();
}
