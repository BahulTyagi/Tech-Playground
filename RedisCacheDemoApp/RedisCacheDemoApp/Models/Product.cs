using System.Text.Json;

namespace RedisCacheDemoApp.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Category { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<string> Tags { get; set; } = new();
}

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime LastLogin { get; set; }
    public UserPreferences Preferences { get; set; } = new();
}

public class UserPreferences
{
    public string Theme { get; set; } = "light";
    public string Language { get; set; } = "en";
    public bool EmailNotifications { get; set; } = true;
}

public class SessionData
{
    public string SessionId { get; set; } = string.Empty;
    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastAccessed { get; set; }
    public Dictionary<string, object> Data { get; set; } = new();
}

public class CacheInfo
{
    public string Key { get; set; } = string.Empty;
    public bool IsFromCache { get; set; }
    public DateTime RetrievedAt { get; set; }
    public string Message { get; set; } = string.Empty;
    public TimeSpan? Expiration { get; set; }
}
