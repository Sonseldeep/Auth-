namespace Auth.Api.DTOs.Auth;

public sealed record TokenRequest(string UserId, string Email, IList<string> Roles);