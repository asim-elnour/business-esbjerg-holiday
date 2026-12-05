using System.Net.Http.Headers;
using System.Net.Http.Json;
using Infrastructure;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Service;

// database wahde lal tests, fa el test classes btistanna baad
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Api.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    // test-db min compose.yaml, mish el database elli bnishtghel fiha
    public const string TestDb = "Host=localhost;Port=5433;Database=holiday;Username=postgres;Password=postgres";
    public const string OwnerEmail = "owner@businessesbjerg.com";
    public const string OwnerPassword = "Secret123";

    // el yom bil tests daiman nafso: el thulatha 1 December 2026
    public DateTimeProviderStub Clock { get; } = new() { FakeNow = new DateTime(2026, 12, 1) };

    public CustomWebApplicationFactory()
    {
        // kol test class byibda bi database jdide min schema.sql, w el app btzid el owner lamma tibda
        using var db = new HolidayDb(new DataOptions<HolidayDb>(new DataOptions().UsePostgreSQL(TestDb)));
        db.Execute(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "schema.sql")));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" ashan el user secrets ma tinqara, bas el settings hadol
        builder.UseEnvironment("Testing");
        builder.UseSetting("DB", TestDb);
        builder.UseSetting("JwtSecret", "a-secret-that-is-only-used-in-these-tests");
        builder.UseSetting("OwnerEmail", OwnerEmail);
        builder.UseSetting("OwnerPassword", OwnerPassword);

        // el saa el mawqufa makan el saa el haqiqiye
        builder.ConfigureServices(services => services.AddSingleton<IDateTimeProvider>(Clock));
    }

    // client fih token, ashan el test yishtaghel ka owner, muhasib aw mowazzaf
    public async Task<HttpClient> ClientAs(string email, string password)
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/Auth/Login", new LoginRequest(email, password));
        var token = (await login.Content.ReadFromJsonAsync<LoginResponse>())!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

// saa mzayyafe lal tests: el waqt elli el test biduh
public class DateTimeProviderStub : IDateTimeProvider
{
    public DateTime FakeNow { get; set; }
    public DateTime Now => FakeNow;
}
