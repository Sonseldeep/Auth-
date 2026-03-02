using Auth.Api.DTOs.Auth;
using Auth.Api.Models;

namespace Auth.Api.DTOs.Users;

public static class UserMappings
{
    public static User ToEntity(this RegisterUserDto dto)
    {
        return new User
        {
            Id = $"u_{Guid.CreateVersion7()}",
            Email = dto.Email,
            Name = dto.Name,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}