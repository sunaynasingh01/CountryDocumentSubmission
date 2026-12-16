using CountryDocument.Api.Data;
using CountryDocument.Api.DTOs;
using CountryDocument.Api.Models;
using CountryDocument.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CountryDocument.Api.Controllers;
[ApiController, Route("api/[controller]")]
public sealed class AuthController(ApplicationDbContext db, TokenService tokens, IPasswordHasher<User> hasher) : ControllerBase
{
    [HttpPost("login"), Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.Include(u => u.Country).SingleOrDefaultAsync(u => u.Email.ToLower() == email, ct);
        if (user is null || !user.IsActive || string.IsNullOrWhiteSpace(user.PasswordHash)) return Unauthorized(new { message = "Invalid email or password." });
        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed) return Unauthorized(new { message = "Invalid email or password." });
        var (token, expires) = tokens.CreateToken(user);
        return Ok(new { accessToken = token, tokenType = "Bearer", expiresAtUtc = expires, user = new { user.Id, user.FullName, user.Email, user.Role, user.CountryId, CountryName = user.Country?.Name } });
    }
}
