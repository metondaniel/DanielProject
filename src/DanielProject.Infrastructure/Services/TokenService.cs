using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DanielProject.Application;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DanielProject.Infrastructure.Services;

public sealed class TokenService : ITokenService
{
    private readonly IOptions<JwtOptions> _jwt;
    public TokenService(IOptions<JwtOptions> jwt) => _jwt = jwt;

    public string CreateToken(MockUser user)
    {
        var opts = _jwt.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opts.Key ?? "SuperSecretDevelopmentKey_ChangeMe"));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddHours(8);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Sub),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("role", user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: opts.Issuer ?? "DanielProject",
            audience: opts.Audience ?? "DanielProject",
            claims: claims,
            expires: expires,
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
