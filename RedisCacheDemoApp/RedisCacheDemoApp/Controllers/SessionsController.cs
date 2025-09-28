using Microsoft.AspNetCore.Mvc;
using RedisCacheDemoApp.Models;
using RedisCacheDemoApp.Services;

namespace RedisCacheDemoApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SessionsController : ControllerBase
    {
        private readonly ISessionService _sessionService;

        public SessionsController(ISessionService sessionService)
        {
            _sessionService = sessionService;
        }

        /// <summary>
        /// Create new session - demonstrates Redis for session storage
        /// </summary>
        [HttpPost("create/{userId}")]
        public async Task<ActionResult<object>> CreateSession(int userId)
        {
            var sessionId = await _sessionService.CreateSessionAsync(userId);
            return Ok(new
            {
                SessionId = sessionId,
                UserId = userId,
                CreatedAt = DateTime.Now,
                ExpiresAfter = "30 minutes of inactivity"
            });
        }

        /// <summary>
        /// Get session data - demonstrates session retrieval with sliding expiration
        /// </summary>
        [HttpGet("{sessionId}")]
        public async Task<ActionResult<SessionData>> GetSession(string sessionId)
        {
            var session = await _sessionService.GetSessionAsync(sessionId);

            if (session == null)
                return NotFound($"Session {sessionId} not found or expired");

            return Ok(session);
        }

        /// <summary>
        /// Update session data - demonstrates session data modification
        /// </summary>
        [HttpPut("{sessionId}")]
        public async Task<ActionResult> UpdateSession(string sessionId, [FromBody] Dictionary<string, object> data)
        {
            var session = await _sessionService.GetSessionAsync(sessionId);

            if (session == null)
                return NotFound($"Session {sessionId} not found or expired");

            // Update session data
            foreach (var kvp in data)
            {
                session.Data[kvp.Key] = kvp.Value;
            }

            await _sessionService.UpdateSessionAsync(session);
            return Ok(new { Message = "Session updated successfully" });
        }

        /// <summary>
        /// Delete session - demonstrates session cleanup
        /// </summary>
        [HttpDelete("{sessionId}")]
        public async Task<ActionResult> DeleteSession(string sessionId)
        {
            await _sessionService.DeleteSessionAsync(sessionId);
            return Ok(new { Message = $"Session {sessionId} deleted successfully" });
        }

        /// <summary>
        /// Get user sessions - demonstrates related data caching
        /// </summary>
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<List<SessionData>>> GetUserSessions(int userId)
        {
            var sessions = await _sessionService.GetUserSessionsAsync(userId);
            return Ok(new
            {
                Sessions = sessions,
                Count = sessions.Count,
                UserId = userId
            });
        }

        /// <summary>
        /// Cleanup expired sessions - demonstrates maintenance operations
        /// </summary>
        [HttpPost("cleanup")]
        public async Task<ActionResult> CleanupExpiredSessions()
        {
            await _sessionService.CleanupExpiredSessionsAsync();
            return Ok(new { Message = "Expired sessions cleanup initiated" });
        }
    }
}