using System.Net;
using System.Net.Http.Json;
using Service;

namespace Api.IntegrationTests;

public class RequestsControllerTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    // full time zay Business Esbjerg: el ithnein lal khamis 7.5 saat, el jumaa 7
    private static readonly WorkWeek FullTime = new(
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(8, 0, 0), new TimeSpan(15, 0, 0));

    private Task<HttpClient> Owner() =>
        factory.ClientAs(CustomWebApplicationFactory.OwnerEmail, CustomWebApplicationFactory.OwnerPassword);

    // mowazzaf full time, w client fih token-o
    private async Task<HttpClient> Employee(HttpClient owner, string name, DateTime firstDay)
    {
        var email = $"{name.ToLower()}@businessesbjerg.com";
        await owner.PostAsJsonAsync("/Users/Create", new CreateUserRequest(email, name, "Secret123", Roles.Employee, firstDay, FullTime));
        return await factory.ClientAs(email, "Secret123");
    }

    // muhasib wahad bas bil system: awwal test bizido, w el baqi byilqo mawjud
    private async Task<HttpClient> Accountant(HttpClient owner)
    {
        await owner.PostAsJsonAsync("/Users/Create", new CreateUserRequest("accounting@businessesbjerg.com", "Accounting", "Secret123", Roles.Accountant, new DateTime(2026, 9, 1), null));
        return await factory.ClientAs("accounting@businessesbjerg.com", "Secret123");
    }

    private static Task<HttpResponseMessage> Ask(HttpClient employee, string account, DateTime firstDay, DateTime lastDay) =>
        employee.PostAsJsonAsync("/Requests/Ask", new AskRequest(account, firstDay, lastDay));

    // saldo ferie 1-5 bi tarikh
    private static async Task<decimal> Weeks1To5On(HttpClient employee, DateTime date)
    {
        var balances = await employee.GetFromJsonAsync<List<BalanceResponse>>($"/Balances/GetMine?date={date:yyyy-MM-dd}");
        return balances!.Single(b => b.Account == HolidayRules.Weeks1To5).OnDate;
    }

    [Fact]
    public async Task Ask_AsEmployee_WaitsAndReservesTheHours()
    {
        // Arrange: Dan full time min 1 September, w el yom bil tests 1 December 2026
        var owner = await Owner();
        var dan = await Employee(owner, "Dan", new DateTime(2026, 9, 1));
        var accounting = await Accountant(owner);
        var before = await Weeks1To5On(dan, new DateTime(2027, 1, 6));

        // Act: 3 ayyam fi January, el ithnein lal arbaa
        var asked = await Ask(dan, HolidayRules.Weeks1To5, new DateTime(2027, 1, 4), new DateTime(2027, 1, 6));
        var request = (await asked.Content.ReadFromJsonAsync<RequestResponse>())!;
        var mine = await dan.GetFromJsonAsync<List<RequestResponse>>("/Requests/GetMine");
        var after = await Weeks1To5On(dan, new DateTime(2027, 1, 6));
        var waiting = await accounting.GetFromJsonAsync<List<WaitingResponse>>("/Requests/GetWaiting");

        // el owner wel muhasib ma bitlubu ijaza, w el mowazzaf ma bishuf talabat el ghair
        var ownerAsks = await Ask(owner, HolidayRules.Weeks1To5, new DateTime(2027, 1, 4), new DateTime(2027, 1, 6));
        var accountantAsks = await Ask(accounting, HolidayRules.Weeks1To5, new DateTime(2027, 1, 4), new DateTime(2027, 1, 6));
        var danSeesWaiting = await dan.GetAsync("/Requests/GetWaiting");

        // Assert: byistanna el muhasib, w el 22.5 saat mahjuzin min hala: 4 shuhur x 15.39 = 61.57
        Assert.Equal(HttpStatusCode.OK, asked.StatusCode);
        Assert.Equal(HolidayRules.Waiting, request.Status);
        Assert.Equal(request.Id, Assert.Single(mine!).Id);
        Assert.Equal(61.57m, before);
        Assert.Equal(39.07m, after);

        // el muhasib bishuf talab Dan maa el tahzir
        var dans = waiting!.Single(w => w.Name == "Dan");
        Assert.Equal(request.Id, dans.Request.Id);
        Assert.Equal(new List<string> { "Less than 5 days in a row" }, dans.Warnings);

        Assert.Equal(HttpStatusCode.Forbidden, ownerAsks.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, accountantAsks.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, danSeesWaiting.StatusCode);
    }

    [Fact]
    public async Task Ask_WithBadDatesOrTooFewHours_IsRefused()
    {
        // Arrange: Eva bdat el yom fa ma kasabat shi lissa, w akhir yom ilha 26 February 2027
        var owner = await Owner();
        var eva = await Employee(owner, "Eva", new DateTime(2026, 12, 1));
        var evaId = (await eva.GetFromJsonAsync<UserResponse>("/Auth/Me"))!.Id;
        await owner.PatchAsJsonAsync("/Users/SetLastDay", new SetLastDayRequest(evaId, new DateTime(2027, 2, 26)));

        // Act: ghalat bil talab nafso
        var backwards = await Ask(eva, HolidayRules.Weeks1To5, new DateTime(2027, 1, 8), new DateTime(2027, 1, 4));
        var weekend = await Ask(eva, HolidayRules.Weeks1To5, new DateTime(2027, 1, 9), new DateTime(2027, 1, 10));
        var today = await Ask(eva, HolidayRules.Weeks1To5, new DateTime(2026, 12, 1), new DateTime(2026, 12, 1));
        var noAccount = await Ask(eva, "week7", new DateTime(2027, 1, 4), new DateTime(2027, 1, 4));

        // byitdarab maa el mahfuz: el saat, el ayyam el mahjuza, akhir yom, el naql el maskur
        var twoWeeks = await Ask(eva, HolidayRules.Weeks1To5, new DateTime(2027, 1, 4), new DateTime(2027, 1, 15));
        var oneWeek = await Ask(eva, HolidayRules.Weeks1To5, new DateTime(2027, 1, 4), new DateTime(2027, 1, 8));
        var sameDay = await Ask(eva, HolidayRules.Weeks1To5, new DateTime(2027, 1, 8), new DateTime(2027, 1, 8));
        var week6 = await Ask(eva, HolidayRules.Week6, new DateTime(2027, 1, 11), new DateTime(2027, 1, 11));
        var afterLastDay = await Ask(eva, HolidayRules.Weeks1To5, new DateTime(2027, 3, 1), new DateTime(2027, 3, 3));
        var transfer = await eva.PostAsync("/Requests/AskTransfer?hours=37", null);

        // Assert: 400 ghalat el talab
        Assert.Equal(HttpStatusCode.BadRequest, backwards.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, weekend.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, today.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noAccount.StatusCode);

        // 409: usbu dain masmuh (15.39 - 37), usbuain la, w nafs el yom ma bintalab marten
        Assert.Equal(HttpStatusCode.Conflict, twoWeeks.StatusCode);
        Assert.Equal(HttpStatusCode.OK, oneWeek.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, sameDay.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, week6.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, afterLastDay.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, transfer.StatusCode);
    }

    [Fact]
    public async Task Approve_And_Decline_AsAccountant_UpdateCalendarAndNeverCancelAStartedHoliday()
    {
        // Arrange: Finn bitlub usbu fi January w usbu fi February
        var owner = await Owner();
        var finn = await Employee(owner, "Finn", new DateTime(2026, 9, 1));
        var accounting = await Accountant(owner);
        var januaryAsked = await Ask(finn, HolidayRules.Weeks1To5, new DateTime(2027, 1, 4), new DateTime(2027, 1, 8));
        var january = (await januaryAsked.Content.ReadFromJsonAsync<RequestResponse>())!;
        var februaryAsked = await Ask(finn, HolidayRules.Weeks1To5, new DateTime(2027, 2, 1), new DateTime(2027, 2, 5));
        var february = (await februaryAsked.Content.ReadFromJsonAsync<RequestResponse>())!;

        // Act: el muhasib biqbal January w birfud February
        var approved = await accounting.PatchAsync($"/Requests/Approve?requestId={january.Id}", null);
        var approvedTwice = await accounting.PatchAsync($"/Requests/Approve?requestId={january.Id}", null);
        var finnApproves = await finn.PatchAsync($"/Requests/Approve?requestId={february.Id}", null);
        var declined = await accounting.PatchAsync($"/Requests/Decline?requestId={february.Id}", null);
        var calendar = await finn.GetFromJsonAsync<List<CalendarRow>>("/Requests/GetCalendar?year=2027&month=1");
        var februaryAgain = await Ask(finn, HolidayRules.Weeks1To5, new DateTime(2027, 2, 1), new DateTime(2027, 2, 5));

        // Finn bitlub yilghi January, w el muhasib biqbal el ilgha
        var cancelAsked = await finn.PostAsync($"/Requests/AskCancel?holidayId={january.Id}", null);
        var cancel = (await cancelAsked.Content.ReadFromJsonAsync<RequestResponse>())!;
        var cancelTwice = await finn.PostAsync($"/Requests/AskCancel?holidayId={january.Id}", null);
        var cancelApproved = await accounting.PatchAsync($"/Requests/Approve?requestId={cancel.Id}", null);
        var mine = await finn.GetFromJsonAsync<List<RequestResponse>>("/Requests/GetMine");
        var calendarAfter = await finn.GetFromJsonAsync<List<CalendarRow>>("/Requests/GetCalendar?year=2027&month=1");
        var balanceAfter = await Weeks1To5On(finn, new DateTime(2027, 1, 8));

        // Finn bitlub yilghi February kaman, bas el muhasib ma biqarrer illa bi awwal yom el ijaza
        var secondFebruary = (await februaryAgain.Content.ReadFromJsonAsync<RequestResponse>())!;
        await accounting.PatchAsync($"/Requests/Approve?requestId={secondFebruary.Id}", null);
        var lateCancelAsked = await finn.PostAsync($"/Requests/AskCancel?holidayId={secondFebruary.Id}", null);
        var lateCancel = (await lateCancelAsked.Content.ReadFromJsonAsync<RequestResponse>())!;

        // el saa btimshi la awwal yom bil ijaza, w baadein btirjaa la 1 December lal tests el tanye
        factory.Clock.FakeNow = new DateTime(2027, 2, 1);
        var lateApproved = await accounting.PatchAsync($"/Requests/Approve?requestId={lateCancel.Id}", null);
        var lateDeclined = await accounting.PatchAsync($"/Requests/Decline?requestId={lateCancel.Id}", null);
        factory.Clock.FakeNow = new DateTime(2026, 12, 1);
        var mineAtTheEnd = await finn.GetFromJsonAsync<List<RequestResponse>>("/Requests/GetMine");

        // Assert: el maqbula bil calendar bi ayyamha el khamse, w el muhasib biqarrer marra wahde
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, approvedTwice.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, finnApproves.StatusCode);
        Assert.Equal(5, calendar!.Single(r => r.Name == "Finn").Days.Count);

        // el marfud ma bihjiz shi, fa nafs el ayyam btintalab marra tanya
        Assert.Equal(HttpStatusCode.OK, declined.StatusCode);
        Assert.Equal(HttpStatusCode.OK, februaryAgain.StatusCode);

        // el ilgha marra wahde, w baado January mish bil calendar w el 37 saat rajaau
        Assert.Equal(HttpStatusCode.OK, cancelAsked.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, cancelTwice.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cancelApproved.StatusCode);
        Assert.Equal(HolidayRules.Cancelled, mine!.Single(r => r.Id == january.Id).Status);
        Assert.Empty(calendarAfter!.Single(r => r.Name == "Finn").Days);
        Assert.Equal(61.57m, balanceAfter);

        // ijaza bdat ma btitlagha: el server byifhas tani lamma el muhasib biqarrer, fa bas el rafd byimshi
        Assert.Equal(HttpStatusCode.OK, lateCancelAsked.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, lateApproved.StatusCode);
        Assert.Equal(HttpStatusCode.OK, lateDeclined.StatusCode);
        Assert.Equal(HolidayRules.Approved, mineAtTheEnd!.Single(r => r.Id == secondFebruary.Id).Status);
    }
}
