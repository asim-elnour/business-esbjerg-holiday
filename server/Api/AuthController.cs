using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace Api;

[ApiController]
[Route("[controller]")]
public class AuthController(AuthService service) : ControllerBase
{
    // el endpoint el wahid elli maftuh bala token
    [AllowAnonymous]
    [HttpPost(nameof(Login))]
    public async Task<LoginResponse> Login([FromBody] LoginRequest request)
    {
        return await service.Login(request);
    }

    [HttpGet(nameof(Me))]
    public async Task<UserResponse> Me()
    {
        // el id min el token elli JwtBearer fahaso aslan
        var id = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return await service.Me(id);
    }
}
