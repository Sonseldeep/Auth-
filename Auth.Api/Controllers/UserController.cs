using System.Security.Claims;
using Auth.Api.Database;
using Auth.Api.DTOs;
using Auth.Api.DTOs.Users;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers;

[Authorize(Roles = Roles.Member)]
[ApiController]
[Route("api/users")]

public sealed class UserController(ApplicationDbContext dbContext, UserContext userContext) : ControllerBase
{
    [HttpGet("{id}")]

    public async Task<ActionResult<UserDto>> GetUserById(string id)
    {
        var userId = await userContext.GetUserIdAsync();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        if (id != userId)
        {
            return Forbid();
        }
        
        var user = await dbContext.Users
            .Where(u => u.Id == id)
            .Select(UserQueries.ProjectToDto())
            .FirstOrDefaultAsync();
        
        if (user is null)
        {
            return NotFound();
        }
        return Ok(user);
    }
    
    [HttpGet("me")] 
    public async Task<ActionResult<UserDto>> GetCurrentUser()
    {
        var userId = await userContext.GetUserIdAsync();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        
        var user = await dbContext.Users
            .Where(u => u.Id == userId)
            .Select(UserQueries.ProjectToDto())
            .FirstOrDefaultAsync();
        
        if (user is null)
        {
            return NotFound();
        }
        return Ok(user);
    }
}