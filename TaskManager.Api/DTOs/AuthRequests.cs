using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.DTOs;

public sealed record RegisterRequest(
    [property: Required, StringLength(100, MinimumLength = 1)] string Name,
    [property: Required, EmailAddress, StringLength(255)] string Email,
    [property: Required, MinLength(6), StringLength(128)] string Password);

public sealed record LoginRequest(
    [property: Required, EmailAddress, StringLength(255)] string Email,
    [property: Required, MinLength(6), StringLength(128)] string Password);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, long UserId, string Name, string Email);
