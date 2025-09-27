using InMemoryCacheApp.Models;
using Microsoft.Extensions.Caching.Memory;

namespace InMemoryCacheApp.Services;

public class UserService : IUserService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<UserService> _logger;
    private const string USER_CACHE_PREFIX = "user_";
    private const string USER_EMAIL_CACHE_PREFIX = "user_email_";

    public UserService(IMemoryCache cache, ILogger<UserService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<User?> GetUserByIdAsync(int id)
    {
        var cacheKey = $"{USER_CACHE_PREFIX}{id}";

        // Demonstrate cache-aside pattern
        if (_cache.TryGetValue(cacheKey, out User? cachedUser) && cachedUser != null)
        {
            _logger.LogInformation($"User {id} found in cache");
            return cachedUser;
        }

        // Simulate database call
        await Task.Delay(800);
        var user = GenerateUsers().FirstOrDefault(u => u.Id == id);

        if (user != null)
        {
            // Cache with tag for easy group invalidation
            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
                SlidingExpiration = TimeSpan.FromMinutes(5),
                Priority = CacheItemPriority.High
            };

            _cache.Set(cacheKey, user, cacheOptions);
            _logger.LogInformation($"User {id} cached");
        }

        return user;
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        var cacheKey = $"{USER_EMAIL_CACHE_PREFIX}{email.ToLower()}";

        if (_cache.TryGetValue(cacheKey, out User? cachedUser) && cachedUser != null)
        {
            _logger.LogInformation($"User with email {email} found in cache");
            return cachedUser;
        }

        await Task.Delay(900);
        var user = GenerateUsers().FirstOrDefault(u =>
            u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));

        if (user != null)
        {
            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
                Priority = CacheItemPriority.High
            };

            _cache.Set(cacheKey, user, cacheOptions);
            _logger.LogInformation($"User with email {email} cached");
        }

        return user;
    }

    public void InvalidateUserCache(int id)
    {
        var cacheKey = $"{USER_CACHE_PREFIX}{id}";
        _cache.Remove(cacheKey);
        _logger.LogInformation($"Cache for user {id} invalidated");
    }

    public void InvalidateAllUserCaches()
    {
        // In a real application, you might use cache tags or keep track of keys
        // For demo purposes, we'll just log
        _logger.LogInformation("All user caches would be invalidated in a real scenario");
    }

    private List<User> GenerateUsers()
    {
        return new List<User>
            {
                new() { Id = 1, Name = "John Doe", Email = "john@example.com", LastLogin = DateTime.Now.AddHours(-2) },
                new() { Id = 2, Name = "Jane Smith", Email = "jane@example.com", LastLogin = DateTime.Now.AddDays(-1) },
                new() { Id = 3, Name = "Bob Johnson", Email = "bob@example.com", LastLogin = DateTime.Now.AddHours(-5) }
            };
    }
}
