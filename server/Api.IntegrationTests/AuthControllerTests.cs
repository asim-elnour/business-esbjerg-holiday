using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Service;

namespace Api.IntegrationTests;

public class AuthControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    private Task<HttpResponseMessage> Login(string email, string password) =>
        client.PostAsJsonAsync("/Auth/Login", new LoginRequest(email, password));

    [Fact]
    public async Task Login_WithRightPassword_ReturnsTokenThatOpensMe()
    {
        // Arrange: el owner elli el app zadato min el settings lamma bdat
        var email = CustomWebApplicationFactory.OwnerEmail;

        // Act
        var login = await Login(email, CustomWebApplicationFactory.OwnerPassword);
        var token = (await login.Content.ReadFromJsonAsync<LoginResponse>())!.Token;
        var role = new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.First(c => c.Type == ClaimTypes.Role).Value;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var me = await client.GetAsync("/Auth/Me");
        var body = await me.Content.ReadAsStringAsync();
        var user = await me.Content.ReadFromJsonAsync<UserResponse>();

        // Assert: el role jowwa el token, w Me bitrajje el owner
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(Roles.Owner, role);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(email, user!.Email);
        Assert.Equal(Roles.Owner, user.Role);

        // el password hash ma byitlaa min el API abadan
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_WithWrongPasswordOrUnknownEmail_Returns401()
    {
        // Act
        var wrongPassword = await Login(CustomWebApplicationFactory.OwnerEmail, "Wrong123");
        var unknownEmail = await Login("nobody@businessesbjerg.com", CustomWebApplicationFactory.OwnerPassword);

        // Assert: nafs el jawab lal tnein, ashan ma nkshef meen mawjud
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(), await unknownEmail.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Me_WithoutValidToken_Returns401()
    {
        // Arrange: token sahih, w nzid harf ala akhro
        var login = await Login(CustomWebApplicationFactory.OwnerEmail, CustomWebApplicationFactory.OwnerPassword);
        var token = (await login.Content.ReadFromJsonAsync<LoginResponse>())!.Token;

        // Act
        var noToken = await client.GetAsync("/Auth/Me");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token + "x");
        var brokenToken = await client.GetAsync("/Auth/Me");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, noToken.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, brokenToken.StatusCode);
    }
}
