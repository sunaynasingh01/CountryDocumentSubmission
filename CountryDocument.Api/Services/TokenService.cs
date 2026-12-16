using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CountryDocument.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace CountryDocument.Api.Services;
public sealed class TokenService(IConfiguration configuration)
{
    public (string Token, DateTime ExpiresAtUtc) CreateToken(User user)
    {
        var section = configuration.GetSection("Jwt");
        var key = section["SigningKey"] ?? throw new InvalidOperationException("JWT signing key is missing.");
        if (Encoding.UTF8.GetByteCount(key) < 32) throw new InvalidOperationException("JWT signing key must be at least 32 bytes.");
        var issuer = section["Issuer"] ?? "CountryDocument.Api";
        var audience = section["Audience"] ?? "CountryDocument.Client";
        var expires = DateTime.UtcNow.AddMinutes(int.TryParse(section["ExpiryMinutes"], out var m) ? m : 60);
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.FullName), new Claim(ClaimTypes.Email, user.Email), new Claim(ClaimTypes.Role, user.Role), new Claim("country_id", user.CountryId.ToString()) };
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(issuer, audience, claims, expires: expires, signingCredentials: credentials);
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
