using Microsoft.Extensions.Caching.Distributed;
using RedisCacheDemoApp.Models;
using RedisCacheDemoApp.Services;
using System.Text.Json;

namespace RedisCacheDemoApp.Services
{
    public class SessionService : ISessionService
    {
        private readonly IDistributedCache _cache;
        private readonly ILogger<SessionService> _logger;
        private const string SESSION_PREFIX = "session:";
        private const string USER_SESSIONS_PREFIX = "user_sessions:";

        public SessionService(IDistributedCache cache, ILogger<SessionService> logger)
        {
            _cache = cache;
            _logger = logger;
        }

        public async Task<string> CreateSessionAsync(int userId)
        {
            var sessionId = Guid.NewGuid().ToString();
            var session = new SessionData
            {
                SessionId = sessionId,
                UserId = userId,
                CreatedAt = DateTime.Now,
                LastAccessed = DateTime.Now
            };

            // Cache session with 30-minute sliding expiration
            var cacheOptions = new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(30) // Session expires after 30 minutes of inactivity
            };

            var sessionKey = $"{SESSION_PREFIX}{sessionId}";
            var serializedSession = JsonSerializer.Serialize(session);
            await _cache.SetStringAsync(sessionKey, serializedSession, cacheOptions);

            // Track user sessions
            await AddToUserSessionsAsync(userId, sessionId);

            _logger.LogInformation($"Session {sessionId} created for user {userId}");
            return sessionId;
        }

        public async Task<SessionData?> GetSessionAsync(string sessionId)
        {
            var sessionKey = $"{SESSION_PREFIX}{sessionId}";
            var cachedData = await _cache.GetStringAsync(sessionKey);

            if (string.IsNullOrEmpty(cachedData))
            {
                return null;
            }

            var session = JsonSerializer.Deserialize<SessionData>(cachedData);
            if (session != null)
            {
                // Update last accessed time
                session.LastAccessed = DateTime.Now;
                await UpdateSessionAsync(session);
            }

            return session;
        }

        public async Task UpdateSessionAsync(SessionData session)
        {
            var sessionKey = $"{SESSION_PREFIX}{session.SessionId}";

            var cacheOptions = new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(30)
            };

            var serializedSession = JsonSerializer.Serialize(session);
            await _cache.SetStringAsync(sessionKey, serializedSession, cacheOptions);

            _logger.LogDebug($"Session {session.SessionId} updated");
        }

        public async Task DeleteSessionAsync(string sessionId)
        {
            var session = await GetSessionAsync(sessionId);
            if (session != null)
            {
                var sessionKey = $"{SESSION_PREFIX}{sessionId}";
                await _cache.RemoveAsync(sessionKey);

                // Remove from user sessions
                await RemoveFromUserSessionsAsync(session.UserId, sessionId);

                _logger.LogInformation($"Session {sessionId} deleted");
            }
        }

        public async Task<List<SessionData>> GetUserSessionsAsync(int userId)
        {
            var userSessionsKey = $"{USER_SESSIONS_PREFIX}{userId}";
            var cachedData = await _cache.GetStringAsync(userSessionsKey);

            if (string.IsNullOrEmpty(cachedData))
            {
                return new List<SessionData>();
            }

            var sessionIds = JsonSerializer.Deserialize<List<string>>(cachedData) ?? new List<string>();
            var sessions = new List<SessionData>();

            foreach (var sessionId in sessionIds)
            {
                var session = await GetSessionAsync(sessionId);
                if (session != null)
                {
                    sessions.Add(session);
                }
            }

            return sessions;
        }

        public async Task CleanupExpiredSessionsAsync()
        {
            // In a real implementation, you would use Redis SCAN to find expired sessions
            // For demo purposes, we'll just log the action
            _logger.LogInformation("Cleanup expired sessions task executed");

            // This would typically be run as a background service
            await Task.CompletedTask;
        }

        private async Task AddToUserSessionsAsync(int userId, string sessionId)
        {
            var userSessionsKey = $"{USER_SESSIONS_PREFIX}{userId}";
            var cachedData = await _cache.GetStringAsync(userSessionsKey);

            var sessionIds = string.IsNullOrEmpty(cachedData)
                ? new List<string>()
                : JsonSerializer.Deserialize<List<string>>(cachedData) ?? new List<string>();

            if (!sessionIds.Contains(sessionId))
            {
                sessionIds.Add(sessionId);

                var cacheOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
                };

                var serializedSessions = JsonSerializer.Serialize(sessionIds);
                await _cache.SetStringAsync(userSessionsKey, serializedSessions, cacheOptions);
            }
        }

        private async Task RemoveFromUserSessionsAsync(int userId, string sessionId)
        {
            var userSessionsKey = $"{USER_SESSIONS_PREFIX}{userId}";
            var cachedData = await _cache.GetStringAsync(userSessionsKey);

            if (!string.IsNullOrEmpty(cachedData))
            {
                var sessionIds = JsonSerializer.Deserialize<List<string>>(cachedData) ?? new List<string>();
                if (sessionIds.Remove(sessionId))
                {
                    var cacheOptions = new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
                    };

                    var serializedSessions = JsonSerializer.Serialize(sessionIds);
                    await _cache.SetStringAsync(userSessionsKey, serializedSessions, cacheOptions);
                }
            }
        }
    }
}