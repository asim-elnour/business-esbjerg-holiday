using System.ComponentModel.DataAnnotations;
using Infrastructure;

namespace Service.UnitTests;

public class RequestTests
{
    private readonly User anna = TestData.Employee(new DateTime(2025, 9, 1));
    private readonly List<Schedule> schedules = new() { TestData.FullTime(new DateTime(2025, 9, 1)) };
    private readonly List<Setting> settings = TestData.Settings();
    private readonly List<DateTime> daysOff = new();
    private readonly List<HolidayRequest> requests = new();

    private void Check(string account, DateTime firstDay, DateTime lastDay) =>
        HolidayRules.CheckRequest(anna, schedules, settings, daysOff, requests, account, firstDay, lastDay);

    private List<string> Warnings(DateTime firstDay, DateTime lastDay, DateTime askedOn) =>
        HolidayRules.Warnings(anna, schedules, settings, daysOff, requests, HolidayRules.Weeks1To5, firstDay, lastDay, askedOn);

    private void AddRequest(DateTime firstDay, DateTime lastDay) =>
        requests.Add(new HolidayRequest { Kind = "holiday", Account = HolidayRules.Weeks1To5, FirstDay = firstDay, LastDay = lastDay, Status = "approved" });

    [Fact]
    public void Wrong_dates_are_refused()
    {
        AddRequest(new DateTime(2026, 12, 7), new DateTime(2026, 12, 11));

        var backwards = Assert.Throws<ValidationException>(() => Check(HolidayRules.Weeks1To5, new DateTime(2026, 12, 11), new DateTime(2026, 12, 7)));
        var weekend = Assert.Throws<ValidationException>(() => Check(HolidayRules.Weeks1To5, new DateTime(2026, 12, 5), new DateTime(2026, 12, 6)));
        var twice = Assert.Throws<ValidationException>(() => Check(HolidayRules.Week6, new DateTime(2026, 12, 10), new DateTime(2026, 12, 14)));

        Assert.Equal("The last day is before the first day", backwards.Message);
        Assert.Equal("There are no working days in these dates", weekend.Message);
        Assert.Equal("Some of these days are already asked for", twice.Message);
    }

    [Fact]
    public void Holiday_debt_is_at_most_one_week_and_0_on_31_August()
    {
        // Anna btibda 1 September: awwal usbu (-37) masmuh, yom zyada la
        Check(HolidayRules.Weeks1To5, new DateTime(2025, 9, 1), new DateTime(2025, 9, 5));
        var tooMuch = Assert.Throws<ValidationException>(() => Check(HolidayRules.Weeks1To5, new DateTime(2025, 9, 1), new DateTime(2025, 9, 8)));

        // el usbu el sadis bala dain, w Anna ma kasabat shi bil 2024
        var week6 = Assert.Throws<ValidationException>(() => Check(HolidayRules.Week6, new DateTime(2026, 3, 2), new DateTime(2026, 3, 2)));

        // 4 asabi fi July, w baadha 7 ayyam fi August: -30.69, bas fi 31 August -15.30
        AddRequest(new DateTime(2026, 7, 6), new DateTime(2026, 7, 31));
        var august = Assert.Throws<ValidationException>(() => Check(HolidayRules.Weeks1To5, new DateTime(2026, 8, 3), new DateTime(2026, 8, 11)));

        Assert.Equal("Not enough hours", tooMuch.Message);
        Assert.Equal("Not enough hours", week6.Message);
        Assert.Equal("The balance can't be below 0 on 31 August", august.Message);
    }

    [Fact]
    public void Warnings_for_the_accountant()
    {
        // el seif bidu 3 shuhur notice, hon shahrain bas
        Assert.Equal(new List<string> { "Short notice" }, Warnings(new DateTime(2027, 7, 5), new DateTime(2027, 7, 23), new DateTime(2027, 5, 10)));

        // barra el seif shahr bikaffi, bas 3 ayyam aqall min 5
        Assert.Equal(new List<string> { "Less than 5 days in a row" }, Warnings(new DateTime(2026, 12, 7), new DateTime(2026, 12, 9), new DateTime(2026, 10, 1)));

        // 3 asabi fi March bikhallu 89.10 saat lal seif, w el seif bidu 111
        Assert.Equal(new List<string> { "Too few hours left for the summer holiday" }, Warnings(new DateTime(2026, 3, 2), new DateTime(2026, 3, 20), new DateTime(2026, 1, 5)));

        // 3 asabi fil seif, matlubin min January: kolshi tamam
        Assert.Empty(Warnings(new DateTime(2026, 7, 6), new DateTime(2026, 7, 24), new DateTime(2026, 1, 5)));
    }

    [Fact]
    public void Cancel_and_transfer()
    {
        // el ijaza bnlghiha qabl ma tibda bas
        var holiday = new HolidayRequest { Kind = "holiday", Account = HolidayRules.Weeks1To5, FirstDay = new DateTime(2026, 12, 7), LastDay = new DateTime(2026, 12, 11), Status = "approved" };
        HolidayRules.CheckCancel(holiday, new DateTime(2026, 12, 1));
        var started = Assert.Throws<ValidationException>(() => HolidayRules.CheckCancel(holiday, new DateTime(2026, 12, 8)));

        // el naql maskur hallaq, w lamma yinfatah usbu wahad bas
        var off = Assert.Throws<ValidationException>(() => HolidayRules.CheckTransfer(schedules, settings, requests, 37m, new DateTime(2026, 10, 15)));
        settings.Add(new Setting { Name = "transfer_enabled", Value = 1m, ValidFrom = new DateTime(2026, 1, 1) });
        HolidayRules.CheckTransfer(schedules, settings, requests, 37m, new DateTime(2026, 10, 15));
        var tooMuch = Assert.Throws<ValidationException>(() => HolidayRules.CheckTransfer(schedules, settings, requests, 37.5m, new DateTime(2026, 10, 15)));

        // 37 saat manqula ma biruhu fi 31 December: 61.57 + 37
        requests.Add(new HolidayRequest { Kind = "transfer", Account = HolidayRules.Weeks1To5, Hours = 37m, Status = "approved", AskedAt = new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero) });
        var balance = HolidayRules.Balance(anna, schedules, settings, daysOff, requests, HolidayRules.Weeks1To5, new DateTime(2027, 1, 1));

        Assert.Equal("This holiday has already started", started.Message);
        Assert.Equal("Transfer is not allowed", off.Message);
        Assert.Equal("You can transfer at most 1 week", tooMuch.Message);
        Assert.Equal(98.57m, balance);
    }
}
