using Infrastructure;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

// database wahde lal tests, fa el test classes btistanna baad
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Api.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    // test-db min compose.yaml, mish el database elli bnishtghel fiha
    public const string TestDb = "Host=localhost;Port=5433;Database=holiday;Username=postgres;Password=postgres";
    public const string OwnerEmail = "owner@businessesbjerg.com";
    public const string OwnerPassword = "Secret123";

    public CustomWebApplicationFactory()
    {
        // kol test class byibda bala users, w el app btzid el owner lamma tibda
        using var db = new HolidayDb(new DataOptions<HolidayDb>(new DataOptions().UsePostgreSQL(TestDb)));
        db.Execute("truncate users cascade");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" ashan el user secrets ma tinqara, bas el settings hadol
        builder.UseEnvironment("Testing");
        builder.UseSetting("DB", TestDb);
        builder.UseSetting("JwtSecret", "a-secret-that-is-only-used-in-these-tests");
        builder.UseSetting("OwnerEmail", OwnerEmail);
        builder.UseSetting("OwnerPassword", OwnerPassword);
    }
}
