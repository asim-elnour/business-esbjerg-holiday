using System.Net;
using System.Net.Http.Json;
using Service;

namespace Api.IntegrationTests;

public class SettingsControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    // saldo ferie 1-5 bi tarikh
    private static async Task<decimal> Weeks1To5On(HttpClient employee, DateTime date)
    {
        var balances = await employee.GetFromJsonAsync<List<BalanceResponse>>($"/Balances/GetMine?date={date:yyyy-MM-dd}");
        return balances!.Single(b => b.Account == HolidayRules.Weeks1To5).OnDate;
    }

    [Fact]
    public async Task AddAndDelete_SettingsAndDaysOff_AsOwner_NeverChangeThePast()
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

        // yom sharike el ithnein 1 March 2027, el yom el wahid elli Carl bishtghel fih bil usbu
        var firmadagAdded = await owner.PostAsJsonAsync("/Settings/AddDayOff", new AddDayOffRequest(new DateTime(2027, 3, 1), "Firmadag"));
        var firmadag = (await firmadagAdded.Content.ReadFromJsonAsync<DayOffResponse>())!;
        var askOnDayOff = await carl.PostAsJsonAsync("/Requests/Ask", new AskRequest(HolidayRules.Weeks1To5, new DateTime(2027, 3, 1), new DateTime(2027, 3, 1)));
        var withNewRate = await Weeks1To5On(carl, new DateTime(2027, 9, 30));

        // Act: el rate el jdid w yom Grundlovsdag byinmasahu, bas qeema bdat w yom fat la
        var planned = (await newRate.Content.ReadFromJsonAsync<SettingResponse>())!;
        var started = (await owner.GetFromJsonAsync<List<SettingResponse>>("/Settings/GetSettings"))!
            .First(s => s.Name == "weeks1to5_days_per_month" && s.ValidFrom.Year == 2000);
        var grundlovsdag = (await dayOff.Content.ReadFromJsonAsync<DayOffResponse>())!;
        var passed = carlSees!.First(d => d.Day == new DateTime(2026, 5, 25));
        var carlDeletes = await carl.DeleteAsync($"/Settings/DeleteDayOff?dayOffId={grundlovsdag.Id}");
        var deletePlanned = await owner.DeleteAsync($"/Settings/DeleteSetting?settingId={planned.Id}");
        var deleteStarted = await owner.DeleteAsync($"/Settings/DeleteSetting?settingId={started.Id}");
        var deleteDayOff = await owner.DeleteAsync($"/Settings/DeleteDayOff?dayOffId={grundlovsdag.Id}");
        var deleteAgain = await owner.DeleteAsync($"/Settings/DeleteDayOff?dayOffId={grundlovsdag.Id}");
        var deletePassed = await owner.DeleteAsync($"/Settings/DeleteDayOff?dayOffId={passed.Id}");
        var addAgain = await owner.PostAsJsonAsync("/Settings/AddDayOff", new AddDayOffRequest(new DateTime(2027, 6, 5), "Grundlovsdag"));
        var settingsAfter = await owner.GetFromJsonAsync<List<SettingResponse>>("/Settings/GetSettings");
        var daysOffAfter = await carl.GetFromJsonAsync<List<DayOffResponse>>("/Settings/GetDaysOff");

        // Act: el mamsuh ma byinhasab: September 2027 rijaa bi 2.08, w 1 March rijaa yom shughl
        var withoutNewRate = await Weeks1To5On(carl, new DateTime(2027, 9, 30));
        await owner.DeleteAsync($"/Settings/DeleteDayOff?dayOffId={firmadag.Id}");
        var askAfterDelete = await carl.PostAsJsonAsync("/Requests/Ask", new AskRequest(HolidayRules.Weeks1To5, new DateTime(2027, 3, 1), new DateTime(2027, 3, 1)));
        var deletePlannedAgain = await owner.DeleteAsync($"/Settings/DeleteSetting?settingId={planned.Id}");
        var addPlannedAgain = await owner.PostAsJsonAsync("/Settings/AddSetting", new AddSettingRequest("weeks1to5_days_per_month", 2.16m, new DateTime(2027, 9, 1)));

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

        // Assert: bas el jay byinmasah, marra wahde, w el madi byidall mitl ma huwwe
        Assert.Equal(HttpStatusCode.Forbidden, carlDeletes.StatusCode);
        Assert.Equal(HttpStatusCode.OK, deletePlanned.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deleteStarted.StatusCode);
        Assert.Equal(HttpStatusCode.OK, deleteDayOff.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deleteAgain.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deletePassed.StatusCode);
        Assert.Null(settingsAfter!.Single(s => s.Id == started.Id).DeletedAt);
        Assert.Null(daysOffAfter!.Single(d => d.Id == passed.Id).DeletedAt);

        // Assert: el mamsuh byidall maa imta w meen, w nafs el yom byinzad marra tanya
        var deletedRate = settingsAfter!.Single(s => s.Id == planned.Id);
        Assert.Equal(factory.Clock.Now, deletedRate.DeletedAt!.Value.LocalDateTime);
        Assert.Equal("System owner", deletedRate.DeletedByName);
        Assert.Equal("System owner", daysOffAfter!.Single(d => d.Id == grundlovsdag.Id).DeletedByName);
        Assert.Equal(HttpStatusCode.OK, addAgain.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deletePlannedAgain.StatusCode);
        Assert.Equal(HttpStatusCode.OK, addPlannedAgain.StatusCode);

        // Assert: Carl 8 saat bil usbu, kol shahr 2.08 / 5 x 8 = 3.328: 12 shahr w September 2027 bi 2.16 (3.456) aw bi 2.08
        Assert.Equal(43.39m, withNewRate);
        Assert.Equal(43.26m, withoutNewRate);
        Assert.Equal(HttpStatusCode.BadRequest, askOnDayOff.StatusCode);
        Assert.Equal(HttpStatusCode.OK, askAfterDelete.StatusCode);
    }
}
