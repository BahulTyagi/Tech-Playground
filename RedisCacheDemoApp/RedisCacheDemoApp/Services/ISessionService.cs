using RedisCacheDemoApp.Models;

namespace RedisCacheDemoApp.Services;

public interface ISessionService
{
    Task<string> CreateSessionAsync(int userId);
    Task<SessionData?> GetSessionAsync(string sessionId);
    Task UpdateSessionAsync(SessionData session);
    Task DeleteSessionAsync(string sessionId);
    Task<List<SessionData>> GetUserSessionsAsync(int userId);
    Task CleanupExpiredSessionsAsync();
}
