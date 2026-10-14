using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TaskManager.Api.Data;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;

namespace TaskManager.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(
    TaskManagerDbContext db,
    IConfiguration configuration,
    IPasswordHasher<User> passwordHasher) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        var name = request.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { message = "Имя не может быть пустым." });

        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { message = "Email не может быть пустым." });

        if (await db.Users.AnyAsync(user => user.Email == email, ct))
            return Conflict(new { message = "Пользователь с таким email уже зарегистрирован." });

        var now = DateTimeOffset.UtcNow;
        var user = new User
        {
            Name = name,
            Email = email,
            CreatedAt = now.UtcDateTime,
            UpdatedAt = now.UtcDateTime,
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        var workspace = new Workspace
        {
            Name = $"Рабочее пространство {user.Name}",
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.Workspaces.Add(workspace);

        db.WorkspaceMembers.Add(new WorkspaceMember
        {
            Workspace = workspace,
            UserId = user.Id,
            Role = WorkspaceRole.Owner,
            JoinedAt = now,
        });

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Ok(CreateResponse(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
            return Unauthorized(new { message = "Неверный email или пароль." });

        var user = await db.Users.SingleOrDefaultAsync(item => item.Email == email, ct);

        if (user is null || user.PasswordHash == "LOCAL_ONLY")
            return Unauthorized(new { message = "Неверный email или пароль." });

        PasswordVerificationResult verification;
        try
        {
            verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        }
        catch (FormatException)
        {
            return Unauthorized(new { message = "Неверный email или пароль." });
        }

        if (verification == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Неверный email или пароль." });

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            await db.SaveChangesAsync(ct);
        }

        return Ok(CreateResponse(user));
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private AuthResponse CreateResponse(User user)
    {
        var key = configuration["Jwt:Key"] ?? Environment.GetEnvironmentVariable("JWT_KEY");
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("JWT ключ не настроен.");

        var issuer = configuration["Jwt:Issuer"] ?? "TaskManager.Api";
        var audience = configuration["Jwt:Audience"] ?? "TaskManager.Frontend";
        var lifetime = configuration.GetValue("Jwt:AccessTokenMinutes", 30);
        var expiresAt = DateTime.UtcNow.AddMinutes(lifetime);

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("name", user.Name),
        };

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new AuthResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            expiresAt,
            user.Id,
            user.Name,
            user.Email);
    }
}