using InMemoryCacheApp.Models;

namespace InMemoryCacheApp.Services;

public interface IUserService
{
    Task<User?> GetUserByIdAsync(int id);
    Task<User?> GetUserByEmailAsync(string email);
    void InvalidateUserCache(int id);
    void InvalidateAllUserCaches();
}
