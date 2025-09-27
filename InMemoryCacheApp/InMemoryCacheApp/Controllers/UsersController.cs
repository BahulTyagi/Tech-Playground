using InMemoryCacheApp.Models;
using InMemoryCacheApp.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InMemoryCacheApp.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>
    /// Get user by ID - demonstrates cache-aside pattern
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
    /// Get user by email - demonstrates caching different query patterns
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
    /// Invalidate user cache - demonstrates targeted cache invalidation
    /// </summary>
    [HttpDelete("{id}/cache")]
    public ActionResult InvalidateUserCache(int id)
    {
        _userService.InvalidateUserCache(id);
        return Ok(new { Message = $"Cache for user {id} invalidated" });
    }

    /// <summary>
    /// Invalidate all user caches
    /// </summary>
    [HttpDelete("cache")]
    public ActionResult InvalidateAllUserCaches()
    {
        _userService.InvalidateAllUserCaches();
        return Ok(new { Message = "All user caches invalidated" });
    }
}
