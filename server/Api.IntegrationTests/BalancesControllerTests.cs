using System.Net;
using System.Net.Http.Json;
using Service;

namespace Api.IntegrationTests;

public class BalancesControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    // full time zay Business Esbjerg: el ithnein lal khamis 7.5 saat, el jumaa 7
    private static readonly WorkWeek FullTime = new(
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 0, 0));

    [Fact]
    public async Task GetMine_And_GetAll_ShowBalancesAndHoursOwedWhenLeaving()
    {
        // Arrange: Gus full time min 1 September 2026, w akhir yom ilo el jumaa 29 January 2027
        var owner = await factory.ClientAs(CustomWebApplicationFactory.OwnerEmail, CustomWebApplicationFactory.OwnerPassword);
        var created = await owner.PostAsJsonAsync("/Users/Create", new CreateUserRequest("gus@businessesbjerg.com", "Gus", "Secret123", Roles.Employee, new DateTime(2026, 9, 1), FullTime));
        var gusId = (await created.Content.ReadFromJsonAsync<UserResponse>())!.Id;
        await owner.PatchAsJsonAsync("/Users/SetLastDay", new SetLastDayRequest(gusId, new DateTime(2027, 1, 29)));
        await owner.PostAsJsonAsync("/Users/Create", new CreateUserRequest("accounting@businessesbjerg.com", "Accounting", "Secret123", Roles.Accountant, new DateTime(2026, 9, 1), null));
        var gus = await factory.ClientAs("gus@businessesbjerg.com", "Secret123");
        var accounting = await factory.ClientAs("accounting@businessesbjerg.com", "Secret123");

        // Act
        var mine = await gus.GetFromJsonAsync<List<BalanceResponse>>("/Balances/GetMine");
        var all = await accounting.GetFromJsonAsync<List<EmployeeBalancesResponse>>("/Balances/GetAll");
        var yesterday = await gus.GetAsync("/Balances/GetMine?date=2026-11-30");
        var gusSeesAll = await gus.GetAsync("/Balances/GetAll");
        var accountantSeesMine = await accounting.GetAsync("/Balances/GetMine");

        // Assert: el yom 3 shuhur x 15.39, w el usbu el sadis lissa ma sar yinsaraf
        var weeks1To5 = mine!.Single(b => b.Account == HolidayRules.Weeks1To5);
        var week6 = mine!.Single(b => b.Account == HolidayRules.Week6);
        Assert.Equal(46.18m, weeks1To5.Today);
        Assert.Equal(0m, week6.Today);

        // el fatra el qadima fadye, w el jdide btikhlas 31 December 2027
        Assert.Equal(new List<Expiry> { new(new DateTime(2026, 12, 31), 0m), new(new DateTime(2027, 12, 31), 76.45m) }, weeks1To5.Expiries);

        // lamma yitlaa: 4 shuhur w 29 yom min January (kol yom 1/30 shahr), hatta el usbu el sadis elli ma sar yinsaraf
        Assert.Equal(76.45m, weeks1To5.Owed);
        Assert.Equal(15.31m, week6.Owed);

        // el muhasib bishuf nafs el arqam
        var gusInAll = all!.Single(e => e.Name == "Gus");
        Assert.Equal(new DateTime(2027, 1, 29), gusInAll.LastDay);
        Assert.Equal(76.45m, gusInAll.Accounts.Single(b => b.Account == HolidayRules.Weeks1To5).Owed);

        // el madi ma bnshufo, w kol wahad bishuf bas elli elo
        Assert.Equal(HttpStatusCode.BadRequest, yesterday.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, gusSeesAll.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, accountantSeesMine.StatusCode);
    }
}
