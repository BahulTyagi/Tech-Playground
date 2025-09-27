namespace InMemoryCacheApp.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Category { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime LastLogin { get; set; }
}

public class CacheInfo
{
    public string Key { get; set; } = string.Empty;
    public bool IsFromCache { get; set; }
    public DateTime RetrievedAt { get; set; }
    public string Message { get; set; } = string.Empty;
}
