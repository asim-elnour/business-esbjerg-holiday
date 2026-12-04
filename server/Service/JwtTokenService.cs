using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Infrastructure;
using Microsoft.IdentityModel.Tokens;

namespace Service;

public interface ITokenService
{
    string GenerateToken(User user);
}

public class JwtTokenService(string secret) : ITokenService
{
    // Program.cs bifhas kol token bnafs el qeyam hadol
    public const string Issuer = "holiday-api";
    public const string Audience = "holiday-api";

    public string GenerateToken(User user)
    {
        // el role bil token ashan [Authorize(Roles)] tishtghel, w ma fi ay sirr: ayy hada byiqdar yiqrah
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

        // saa wahde bas, ashan el logout bimsah el token min el client bas
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
