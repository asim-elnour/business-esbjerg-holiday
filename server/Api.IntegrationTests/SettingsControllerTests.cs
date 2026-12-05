using System.Net;
using System.Net.Http.Json;
using Service;

namespace Api.IntegrationTests;

public class SettingsControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task AddSetting_And_AddDayOff_AsOwner_OnlyFromToday()
    {
        // Arrange: el owner w Carl el mowazzaf (bishtghel el ithnein bas), w el yom bil tests 1 December 2026
        var owner = await factory.ClientAs(CustomWebApplicationFactory.OwnerEmail, CustomWebApplicationFactory.OwnerPassword);
        var mondays = new WorkWeek(new TimeSpan(8, 0, 0), new TimeSpan(16, 0, 0), null, null, null, null, null, null, null, null);
        await owner.PostAsJsonAsync("/Users/Create", new CreateUserRequest("carl@businessesbjerg.com", "Carl", "Secret123", Roles.Employee, new DateTime(2026, 9, 1), mondays));
        var carl = await factory.ClientAs("carl@businessesbjerg.com", "Secret123");

        // Act: rate jdid lal sana el jaye, w yom ijaza jdid
        var newRate = await owner.PostAsJsonAsync("/Settings/AddSetting", new AddSettingRequest("weeks1to5_days_per_month", 2.16m, new DateTime(2027, 9, 1)));
        var sameDate = await owner.PostAsJsonAsync("/Settings/AddSetting", new AddSettingRequest("weeks1to5_days_per_month", 2.20m, new DateTime(2027, 9, 1)));
        var past = await owner.PostAsJsonAsync("/Settings/AddSetting", new AddSettingRequest("weeks1to5_days_per_month", 2.16m, new DateTime(2026, 11, 30)));
        var unknown = await owner.PostAsJsonAsync("/Settings/AddSetting", new AddSettingRequest("free_pizza", 1m, new DateTime(2027, 1, 1)));
        var carlAdds = await carl.PostAsJsonAsync("/Settings/AddSetting", new AddSettingRequest("transfer_enabled", 1m, new DateTime(2027, 1, 1)));
        var dayOff = await owner.PostAsJsonAsync("/Settings/AddDayOff", new AddDayOffRequest(new DateTime(2027, 6, 5), "Grundlovsdag"));
        var christmasEve = await owner.PostAsJsonAsync("/Settings/AddDayOff", new AddDayOffRequest(new DateTime(2026, 12, 24), "Juleaftensdag"));
        var pastDay = await owner.PostAsJsonAsync("/Settings/AddDayOff", new AddDayOffRequest(new DateTime(2026, 11, 30), "Too late"));
        var carlSees = await carl.GetFromJsonAsync<List<DayOffResponse>>("/Settings/GetDaysOff");

        // Assert: min el yom w jay bas, w el mowazzaf ma bighayyer el qawanin bas bishuf el ijazat
        Assert.Equal(HttpStatusCode.OK, newRate.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, sameDate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, past.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, carlAdds.StatusCode);
        Assert.Equal(HttpStatusCode.OK, dayOff.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, christmasEve.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, pastDay.StatusCode);
        Assert.Contains(carlSees!, d => d.Name == "Grundlovsdag");
    }
}
