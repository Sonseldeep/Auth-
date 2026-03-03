using Auth.Api.Database;
using Auth.Api.DTOs;
using Auth.Api.DTOs.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]

public sealed class UserController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("{id}")]

    public async Task<ActionResult<UserDto>> GetUserById(string id)
    {
        UserDto? user = await dbContext.Users
            .Where(u => u.Id == id)
            .Select(UserQueries.ProjectToDto())
            .FirstOrDefaultAsync();
        if (user is null)
        {
            return NotFound();
        }
        return Ok(user);
    }
}