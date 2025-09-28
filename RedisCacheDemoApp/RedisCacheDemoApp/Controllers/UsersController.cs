using Microsoft.AspNetCore.Mvc;
using RedisCacheDemoApp.Models;
using RedisCacheDemoApp.Services;

namespace RedisCacheDemoApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Get user by ID - demonstrates Redis cache-aside pattern
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUser(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);

            if (user == null)
                return NotFound($"User with ID {id} not found");

            return Ok(user);
        }

        /// <summary>
        /// Get user by email - demonstrates multiple cache keys for same data
        /// </summary>
        [HttpGet("by-email/{email}")]
        public async Task<ActionResult<User>> GetUserByEmail(string email)
        {
            var user = await _userService.GetUserByEmailAsync(email);

            if (user == null)
                return NotFound($"User with email {email} not found");

            return Ok(user);
        }

        /// <summary>
        /// Update user - demonstrates cache refresh strategy
        /// </summary>
        [HttpPut("{id}")]
        public async Task<ActionResult<User>> UpdateUser(int id, [FromBody] User user)
        {
            user.Id = id;
            var updatedUser = await _userService.UpdateUserAsync(user);
            return Ok(updatedUser);
        }

        /// <summary>
        /// Get active users - demonstrates time-sensitive caching
        /// </summary>
        [HttpGet("active")]
        public async Task<ActionResult<List<User>>> GetActiveUsers()
        {
            var activeUsers = await _userService.GetActiveUsersAsync();
            return Ok(new
            {
                Users = activeUsers,
                Count = activeUsers.Count,
                LastWeekOnly = true,
                Timestamp = DateTime.Now
            });
        }

        /// <summary>
        /// Invalidate user cache - demonstrates targeted cache invalidation
        /// </summary>
        [HttpDelete("{id}/cache")]
        public async Task<ActionResult> InvalidateUserCache(int id)
        {
            await _userService.InvalidateUserCacheAsync(id);
            return Ok(new { Message = $"Cache for user {id} invalidated" });
        }
    }
}
