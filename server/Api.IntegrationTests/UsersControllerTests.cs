using System.Net;
using System.Net.Http.Json;
using Service;

namespace Api.IntegrationTests;

public class UsersControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    // full time zay Business Esbjerg: el ithnein lal khamis 8-15:30, el jumaa 8-15
    private static readonly WorkWeek FullTime = new(
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 0, 0));

    // mowazzaf bibda el arbaa 2 September 2026, w esmo elli qabl el @ bil email
    private static CreateUserRequest Employee(string email) =>
        new(email, email.Split('@')[0], "Secret123", Roles.Employee, new DateTime(2026, 9, 2), FullTime);

    private static CreateUserRequest Accountant(string email) =>
        new(email, "Accounting", "Secret123", Roles.Accountant, new DateTime(2026, 9, 1), null);

    private Task<HttpClient> Owner() =>
        factory.ClientAs(CustomWebApplicationFactory.OwnerEmail, CustomWebApplicationFactory.OwnerPassword);

    [Fact]
    public async Task Create_And_AddSchedule_AsOwnerAndAccountant_KeepFullHistory()
    {
        // Arrange
        var owner = await Owner();

        // Act: el owner bizid Anna w el muhasib, w muhasib tani ma bisir
        var created = await owner.PostAsJsonAsync("/Users/Create", Employee("anna@businessesbjerg.com"));
        var anna = (await created.Content.ReadFromJsonAsync<UserResponse>())!;
        var accountant = await owner.PostAsJsonAsync("/Users/Create", Accountant("accounting@businessesbjerg.com"));
        var secondAccountant = await owner.PostAsJsonAsync("/Users/Create", Accountant("accounting2@businessesbjerg.com"));

        // el muhasib bizid part time min el ithnein el jaye, el jumaa bala shughl
        var accounting = await factory.ClientAs("accounting@businessesbjerg.com", "Secret123");
        var partTime = FullTime with { FridayFrom = null, FridayTo = null };
        var added = await accounting.PostAsJsonAsync("/Users/AddSchedule", new AddScheduleRequest(anna.Id, new DateTime(2026, 12, 7), partTime));
        var history = (await accounting.GetFromJsonAsync<List<ScheduleResponse>>($"/Users/GetSchedules?userId={anna.Id}"))!;
        var allUsers = await accounting.GetStringAsync("/Users/GetAll");
        var annaLogin = await factory.CreateClient().PostAsJsonAsync("/Auth/Login", new LoginRequest("anna@businessesbjerg.com", "Secret123"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, accountant.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondAccountant.StatusCode);
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);

        // awwal schedule min el ithnein qabl awwal yom, w el qadim byidall baad el jdid
        Assert.Equal(new[] { new DateTime(2026, 8, 31), new DateTime(2026, 12, 7) }, history.Select(s => s.ValidFrom));
        Assert.Null(history[1].Week.FridayFrom);

        // meen zad kol schedule w imta: el owner lamma zad Anna, w el muhasib el part time
        Assert.Equal(new[] { "System owner", "Accounting" }, history.Select(s => s.CreatedByName));
        Assert.Equal(factory.Clock.Now, history[1].CreatedAt.LocalDateTime);

        // el password hash ma byitlaa, w Anna btiqdar tidkhol
        Assert.DoesNotContain("password", allUsers, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK, annaLogin.StatusCode);
    }

    [Fact]
    public async Task Create_AddSchedule_And_SetLastDay_WithWrongRoleOrData_AreRefused()
    {
        // Arrange: Bob mowazzaf
        var owner = await Owner();
        var created = await owner.PostAsJsonAsync("/Users/Create", Employee("bob@businessesbjerg.com"));
        var bobId = (await created.Content.ReadFromJsonAsync<UserResponse>())!.Id;
        var bob = await factory.ClientAs("bob@businessesbjerg.com", "Secret123");

        // Act: el mowazzaf ma bizid users wala schedules
        var bobCreates = await bob.PostAsJsonAsync("/Users/Create", Employee("carl@businessesbjerg.com"));
        var bobAddsSchedule = await bob.PostAsJsonAsync("/Users/AddSchedule", new AddScheduleRequest(bobId, new DateTime(2026, 12, 7), FullTime));

        // el owner bighlat bil data
        var secondOwner = await owner.PostAsJsonAsync("/Users/Create", Employee("boss@businessesbjerg.com") with { Role = Roles.Owner, Week = null });
        var otherDomain = await owner.PostAsJsonAsync("/Users/Create", Employee("bob@gmail.com"));
        var sameEmail = await owner.PostAsJsonAsync("/Users/Create", Employee("bob@businessesbjerg.com"));
        var wednesday = await owner.PostAsJsonAsync("/Users/AddSchedule", new AddScheduleRequest(bobId, new DateTime(2026, 12, 9), FullTime));
        var pastMonday = await owner.PostAsJsonAsync("/Users/AddSchedule", new AddScheduleRequest(bobId, new DateTime(2026, 11, 30), FullTime));

        // Bob bitlub usbu fi January, fa akhir yom ma byiji fi nuss el ijaza, w baado ma fi schedule
        await bob.PostAsJsonAsync("/Requests/Ask", new AskRequest(HolidayRules.Weeks1To5, new DateTime(2027, 1, 4), new DateTime(2027, 1, 8)));
        var lastDayInHoliday = await owner.PatchAsJsonAsync("/Users/SetLastDay", new SetLastDayRequest(bobId, new DateTime(2027, 1, 6)));
        var lastDay = await owner.PatchAsJsonAsync("/Users/SetLastDay", new SetLastDayRequest(bobId, new DateTime(2027, 1, 29)));
        var weekAfterLastDay = await owner.PostAsJsonAsync("/Users/AddSchedule", new AddScheduleRequest(bobId, new DateTime(2027, 2, 1), FullTime));

        // el saa btimshi la baad ma Bob tarak, w baadein btirjaa la 1 December lal tests el tanye
        factory.Clock.FakeNow = new DateTime(2027, 2, 1);
        var afterLeaving = await owner.PatchAsJsonAsync("/Users/SetLastDay", new SetLastDayRequest(bobId, new DateTime(2027, 6, 30)));
        factory.Clock.FakeNow = new DateTime(2026, 12, 1);

        // Assert: 403 ghalat el role, 400 ghalat el talab, 409 byitdarab maa el mahfuz
        Assert.Equal(HttpStatusCode.Forbidden, bobCreates.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, bobAddsSchedule.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, secondOwner.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, otherDomain.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, sameEmail.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, wednesday.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, pastMonday.StatusCode);

        // akhir yom: mish qabl ijaza, la schedule baado, w baad ma tarak ma byitghayyar
        Assert.Equal(HttpStatusCode.Conflict, lastDayInHoliday.StatusCode);
        Assert.Equal(HttpStatusCode.OK, lastDay.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, weekAfterLastDay.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, afterLeaving.StatusCode);
    }
}
