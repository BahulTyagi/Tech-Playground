using Microsoft.Extensions.Caching.Distributed;
using RedisCacheDemoApp.Models;
using System.Text.Json;

namespace RedisCacheDemoApp.Services;

public class UserService : IUserService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<UserService> _logger;
    private const string USER_CACHE_PREFIX = "user:id:";
    private const string USER_EMAIL_CACHE_PREFIX = "user:email:";
    private const string ACTIVE_USERS_KEY = "users:active";

    public UserService(IDistributedCache cache, ILogger<UserService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<User?> GetUserByIdAsync(int id)
    {
        var cacheKey = $"{USER_CACHE_PREFIX}{id}";

        // Try Redis cache first
        var cachedData = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedData))
        {
            _logger.LogInformation($"User {id} found in Redis cache");
            return JsonSerializer.Deserialize<User>(cachedData);
        }

        // Simulate database call
        await Task.Delay(800);
        var user = GenerateUsers().FirstOrDefault(u => u.Id == id);

        if (user != null)
        {
            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
                SlidingExpiration = TimeSpan.FromMinutes(15)
            };

            var serializedData = JsonSerializer.Serialize(user);
            await _cache.SetStringAsync(cacheKey, serializedData, cacheOptions);
            _logger.LogInformation($"User {id} cached in Redis");
        }

        return user;
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        var cacheKey = $"{USER_EMAIL_CACHE_PREFIX}{email.ToLower()}";

        var cachedData = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedData))
        {
            _logger.LogInformation($"User with email {email} found in Redis cache");
            return JsonSerializer.Deserialize<User>(cachedData);
        }

        await Task.Delay(900);
        var user = GenerateUsers().FirstOrDefault(u =>
            u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));

        if (user != null)
        {
            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(20)
            };

            var serializedData = JsonSerializer.Serialize(user);
            await _cache.SetStringAsync(cacheKey, serializedData, cacheOptions);
            _logger.LogInformation($"User with email {email} cached in Redis");
        }

        return user;
    }

    public async Task<User> UpdateUserAsync(User user)
    {
        // Simulate database update
        await Task.Delay(600);

        // Update both caches (by ID and email)
        var idCacheKey = $"{USER_CACHE_PREFIX}{user.Id}";
        var emailCacheKey = $"{USER_EMAIL_CACHE_PREFIX}{user.Email.ToLower()}";

        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
            SlidingExpiration = TimeSpan.FromMinutes(15)
        };

        var serializedData = JsonSerializer.Serialize(user);
        await _cache.SetStringAsync(idCacheKey, serializedData, cacheOptions);
        await _cache.SetStringAsync(emailCacheKey, serializedData, cacheOptions);

        // Invalidate active users cache since user data changed
        await _cache.RemoveAsync(ACTIVE_USERS_KEY);

        _logger.LogInformation($"User {user.Id} updated and cache refreshed");
        return user;
    }

    public async Task InvalidateUserCacheAsync(int id)
    {
        var user = await GetUserByIdAsync(id);
        if (user != null)
        {
            var idCacheKey = $"{USER_CACHE_PREFIX}{id}";
            var emailCacheKey = $"{USER_EMAIL_CACHE_PREFIX}{user.Email.ToLower()}";

            await _cache.RemoveAsync(idCacheKey);
            await _cache.RemoveAsync(emailCacheKey);
            await _cache.RemoveAsync(ACTIVE_USERS_KEY);

            _logger.LogInformation($"Cache for user {id} invalidated");
        }
    }

    public async Task<List<User>> GetActiveUsersAsync()
    {
        var cachedData = await _cache.GetStringAsync(ACTIVE_USERS_KEY);
        if (!string.IsNullOrEmpty(cachedData))
        {
            _logger.LogInformation("Active users retrieved from Redis cache");
            return JsonSerializer.Deserialize<List<User>>(cachedData) ?? new List<User>();
        }

        // Simulate complex database query
        await Task.Delay(1500);
        var activeUsers = GenerateUsers().Where(u =>
            u.LastLogin >= DateTime.Now.AddDays(-7)).ToList();

        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) // Shorter cache for dynamic data
        };

        var serializedData = JsonSerializer.Serialize(activeUsers);
        await _cache.SetStringAsync(ACTIVE_USERS_KEY, serializedData, cacheOptions);

        return activeUsers;
    }

    private List<User> GenerateUsers()
    {
        return new List<User>
        {
            new() {
                Id = 1, Name = "John Doe", Email = "john@example.com",
                LastLogin = DateTime.Now.AddHours(-2),
                Preferences = new() { Theme = "dark", Language = "en", EmailNotifications = true }
            },
            new() {
                Id = 2, Name = "Jane Smith", Email = "jane@example.com",
                LastLogin = DateTime.Now.AddDays(-1),
                Preferences = new() { Theme = "light", Language = "es", EmailNotifications = false }
            },
            new() {
                Id = 3, Name = "Bob Johnson", Email = "bob@example.com",
                LastLogin = DateTime.Now.AddHours(-5),
                Preferences = new() { Theme = "dark", Language = "fr", EmailNotifications = true }
            }
        };
    }
}