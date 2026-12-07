using System.ComponentModel.DataAnnotations;
using Infrastructure;

namespace Service.UnitTests;

public class HolidayRulesTests
{
    // kol test byibda min jdid: Anna full time min 1 September 2025, bala talabat
    private readonly User anna = TestData.Employee(new DateTime(2025, 9, 1));
    private readonly List<Schedule> schedules = new() { TestData.FullTime(new DateTime(2025, 9, 1)) };
    private readonly List<Setting> settings = TestData.Settings();
    private readonly List<DateTime> daysOff = new();
    private readonly List<HolidayRequest> requests = new();

    private decimal Earned(User user, List<Schedule> userSchedules, string account, int year, int month) =>
        Math.Round(HolidayRules.EarnedInMonth(user, userSchedules, settings, account, year, month), 2);

    private decimal Balance(string account, DateTime date) =>
        HolidayRules.Balance(anna, schedules, settings, daysOff, requests, account, date);

    private void Check(string account, DateTime firstDay, DateTime lastDay) =>
        HolidayRules.CheckRequest(anna, schedules, settings, daysOff, requests, account, firstDay, lastDay);

    private List<string> Warnings(DateTime firstDay, DateTime lastDay, DateTime askedOn) =>
        HolidayRules.Warnings(anna, schedules, settings, daysOff, requests, HolidayRules.Weeks1To5, firstDay, lastDay, askedOn);

    private void AddRequest(DateTime firstDay, DateTime lastDay) =>
        requests.Add(new HolidayRequest { Kind = "holiday", Account = HolidayRules.Weeks1To5, FirstDay = firstDay, LastDay = lastDay, Status = "approved" });

    [Fact]
    public void DayCost_WithScheduleChangeAndDayOff_ReturnsHoursOfThatDay()
    {
        // Arrange: min 2 November part time, w 24 December ijaza rasmiya
        schedules.Add(TestData.PartTime(new DateTime(2026, 11, 2)));
        daysOff.Add(new DateTime(2026, 12, 24));

        // Act
        var tuesday = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 10, 27));
        var friday = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 10, 30));
        var saturday = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 10, 31));
        var partTimeDay = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 11, 3));
        var dayOff = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 12, 24));

        // Assert: el thulatha 7.5, el jumaa 7, el sabt 0, el part time 6
        Assert.Equal(7.5m, tuesday);
        Assert.Equal(7m, friday);
        Assert.Equal(0m, saturday);
        Assert.Equal(6m, partTimeDay);

        // el ijaza el rasmiya ma btkallef shi
        Assert.Equal(0m, dayOff);
    }

    [Fact]
    public void EarnedInMonth_WithHoursRatesAndDates_EarnsForWhatWasWorked()
    {
        // Arrange: part time, wahad bada bi nuss September, w wahad tarak 10 October
        var partTime = new List<Schedule> { TestData.PartTime(new DateTime(2025, 9, 1)) };
        var newPerson = TestData.Employee(new DateTime(2026, 9, 21));
        var leaving = TestData.Employee(new DateTime(2025, 9, 1), new DateTime(2026, 10, 10));

        // rate jdid min March 2027 (bnuss sanat el ferie), w el usbu el sadis maskur min 2027
        settings.Add(new Setting { Name = "weeks1to5_days_per_month", Value = 2.16m, ValidFrom = new DateTime(2027, 3, 1) });
        settings.Add(new Setting { Name = "week6_enabled", Value = 0m, ValidFrom = new DateTime(2027, 1, 1) });

        // Act
        var fullTimeOctober = Earned(anna, schedules, HolidayRules.Weeks1To5, 2026, 10);
        var fullTimeWeek6 = Earned(anna, schedules, HolidayRules.Week6, 2026, 10);
        var partTimeOctober = Earned(anna, partTime, HolidayRules.Weeks1To5, 2026, 10);
        var partTimeWeek6 = Earned(anna, partTime, HolidayRules.Week6, 2026, 10);
        var september2026 = Earned(anna, schedules, HolidayRules.Weeks1To5, 2026, 9);
        var march2027 = Earned(anna, schedules, HolidayRules.Weeks1To5, 2027, 3);
        var september2027 = Earned(anna, schedules, HolidayRules.Weeks1To5, 2027, 9);
        var week6Off = Earned(anna, schedules, HolidayRules.Week6, 2027, 10);
        var startedMidMonth = Earned(newPerson, schedules, HolidayRules.Weeks1To5, 2026, 9);
        var startedMidMonthWeek6 = Earned(newPerson, schedules, HolidayRules.Week6, 2026, 9);
        var leftMidMonth = Earned(leaving, schedules, HolidayRules.Week6, 2026, 10);
        var afterLeaving = Earned(leaving, schedules, HolidayRules.Week6, 2026, 11);

        // Assert: full time w part time fi October 2026
        Assert.Equal(15.39m, fullTimeOctober);
        Assert.Equal(3.08m, fullTimeWeek6);
        Assert.Equal(12.48m, partTimeOctober);
        Assert.Equal(2.50m, partTimeWeek6);

        // el rate el jdid ma bighayyer el madi wala el sana elli bdat, byibda min 1 September 2027
        Assert.Equal(15.39m, september2026);
        Assert.Equal(15.39m, march2027);
        Assert.Equal(15.98m, september2027);
        Assert.Equal(0m, week6Off);

        // bidaya aw nihaya bi nuss el shahr: bas el ayyam elli ishtaghal fiha
        Assert.Equal(5.13m, startedMidMonth);
        Assert.Equal(1.03m, startedMidMonthWeek6);
        Assert.Equal(1.03m, leftMidMonth);
        Assert.Equal(0m, afterLeaving);
    }

    [Fact]
    public void Balance_WithHolidayTaken_CountsOnlyUsableHoursOldestFirst()
    {
        // Arrange: yom ijaza wahad, el ithnein 7 September 2026 (7.5 saat)
        AddRequest(new DateTime(2026, 9, 7), new DateTime(2026, 9, 7));

        // Act
        var week6April = Balance(HolidayRules.Week6, new DateTime(2026, 4, 30));
        var week6May = Balance(HolidayRules.Week6, new DateTime(2026, 5, 1));
        var endOfSeptember = Balance(HolidayRules.Weeks1To5, new DateTime(2026, 9, 30));
        var expiries = HolidayRules.Expiries(anna, schedules, settings, daysOff, requests, HolidayRules.Weeks1To5, new DateTime(2026, 10, 15));
        var newYear = Balance(HolidayRules.Weeks1To5, new DateTime(2027, 1, 1));

        // Assert: el usbu el sadis bisir masmuh min 1 May el sana el jaya: 4 shuhur x 3.083
        Assert.Equal(0m, week6April);
        Assert.Equal(12.33m, week6May);

        // 13 shahr x 15.39, naqis 7.5
        Assert.Equal(192.60m, endOfSeptember);

        // el yom ansaraf min el fatra el qadima: 184.70 - 7.5 = 177.20 la 31 December
        Assert.Equal(new List<Expiry> { new(new DateTime(2026, 12, 31), 177.20m), new(new DateTime(2027, 12, 31), 184.70m) }, expiries);

        // baad 31 December el 177.20 biruhu, w bidall bas el fatra el jdida
        Assert.Equal(61.57m, newYear);
    }

    [Fact]
    public void Balance_WithScheduleChange_KeepsTheNumberOfDays()
    {
        // Arrange: min 1 December part time, 6 el yom
        schedules.Add(TestData.PartTime(new DateTime(2025, 12, 1)));

        // Act
        var lastFullTimeDay = Balance(HolidayRules.Weeks1To5, new DateTime(2025, 11, 30));
        var firstPartTimeDay = Balance(HolidayRules.Weeks1To5, new DateTime(2025, 12, 1));

        // Assert: 3 shuhur full time = 46.18 saat = 6.24 ayyam (7.4 el yom), w 6.24 x 6 = 37.44
        Assert.Equal(46.18m, lastFullTimeDay);
        Assert.Equal(37.44m, firstPartTimeDay);
    }

    [Fact]
    public void Balance_WithTransfer_KeepsOneWeekAfterNewYear()
    {
        // Arrange: naql 37 saat, matlub fi October 2026
        requests.Add(new HolidayRequest { Kind = "transfer", Account = HolidayRules.Weeks1To5, Hours = 37m, Status = "approved", AskedAt = new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero) });

        // Act
        var newYear = Balance(HolidayRules.Weeks1To5, new DateTime(2027, 1, 1));

        // Assert: el 37 saat ma biruhu fi 31 December: 61.57 + 37
        Assert.Equal(98.57m, newYear);
    }

    [Fact]
    public void CheckRequest_WithWrongDates_Throws()
    {
        // Arrange: ijaza maqbula 7-11 December 2026
        AddRequest(new DateTime(2026, 12, 7), new DateTime(2026, 12, 11));

        // Act: talab ghalat = ValidationException (400), byitdarab maa el mahfuz = InvalidOperationException (409)
        var backwards = Assert.Throws<ValidationException>(() => Check(HolidayRules.Weeks1To5, new DateTime(2026, 12, 11), new DateTime(2026, 12, 7)));
        var weekend = Assert.Throws<ValidationException>(() => Check(HolidayRules.Weeks1To5, new DateTime(2026, 12, 5), new DateTime(2026, 12, 6)));
        var twice = Assert.Throws<InvalidOperationException>(() => Check(HolidayRules.Week6, new DateTime(2026, 12, 10), new DateTime(2026, 12, 14)));

        // Assert
        Assert.Equal("The last day is before the first day", backwards.Message);
        Assert.Equal("There are no working days in these dates", weekend.Message);
        Assert.Equal("Some of these days are already asked for", twice.Message);
    }

    [Fact]
    public void CheckRequest_WithTooMuchDebt_Throws()
    {
        // Arrange: 4 asabi fi July 2026, bas lal fahs el akhir
        var withJuly = new List<HolidayRequest> { new() { Kind = "holiday", Account = HolidayRules.Weeks1To5, FirstDay = new DateTime(2026, 7, 6), LastDay = new DateTime(2026, 7, 31), Status = "approved" } };

        // Act: Anna btibda 1 September, awwal usbu (-37) masmuh, yom zyada la
        Check(HolidayRules.Weeks1To5, new DateTime(2025, 9, 1), new DateTime(2025, 9, 5));
        var tooMuch = Assert.Throws<InvalidOperationException>(() => Check(HolidayRules.Weeks1To5, new DateTime(2025, 9, 1), new DateTime(2025, 9, 8)));

        // el usbu el sadis bala dain, w Anna ma kasabat shi bil 2024
        var week6 = Assert.Throws<InvalidOperationException>(() => Check(HolidayRules.Week6, new DateTime(2026, 3, 2), new DateTime(2026, 3, 2)));

        // 7 ayyam fi August baad July: -30.69, bas fi 31 August -15.30
        var august = Assert.Throws<InvalidOperationException>(() => HolidayRules.CheckRequest(anna, schedules, settings, daysOff, withJuly, HolidayRules.Weeks1To5, new DateTime(2026, 8, 3), new DateTime(2026, 8, 11)));

        // Assert
        Assert.Equal("Not enough hours", tooMuch.Message);
        Assert.Equal("Not enough hours", week6.Message);
        Assert.Equal("The balance can't be below 0 on 31 August", august.Message);
    }

    [Fact]
    public void Warnings_WithRiskyRequests_ReturnsAWarningForEach()
    {
        // Act: el seif bidu 3 shuhur notice, hon shahrain bas
        var shortNotice = Warnings(new DateTime(2027, 7, 5), new DateTime(2027, 7, 23), new DateTime(2027, 5, 10));

        // barra el seif shahr bikaffi, bas 3 ayyam aqall min 5
        var fewDays = Warnings(new DateTime(2026, 12, 7), new DateTime(2026, 12, 9), new DateTime(2026, 10, 1));

        // 3 asabi fi March bikhallu 89.10 saat lal seif, w el seif bidu 111
        var lowSummer = Warnings(new DateTime(2026, 3, 2), new DateTime(2026, 3, 20), new DateTime(2026, 1, 5));

        // 3 asabi fil seif, matlubin min January: kolshi tamam
        var allFine = Warnings(new DateTime(2026, 7, 6), new DateTime(2026, 7, 24), new DateTime(2026, 1, 5));

        // el usbu el sadis el mowazzaf biqarrer imta, fa bala tahzirat hatta law qarib
        var week6 = HolidayRules.Warnings(anna, schedules, settings, daysOff, requests, HolidayRules.Week6, new DateTime(2026, 12, 7), new DateTime(2026, 12, 9), new DateTime(2026, 12, 1));

        // Assert
        Assert.Equal(new List<string> { "Short notice" }, shortNotice);
        Assert.Equal(new List<string> { "Less than 5 days in a row" }, fewDays);
        Assert.Equal(new List<string> { "Too few hours left for the summer holiday" }, lowSummer);
        Assert.Empty(allFine);
        Assert.Empty(week6);
    }

    [Fact]
    public void CheckCancel_AfterTheHolidayStarted_Throws()
    {
        // Arrange: ijaza maqbula 7-11 December 2026
        var holiday = new HolidayRequest { Kind = "holiday", Account = HolidayRules.Weeks1To5, FirstDay = new DateTime(2026, 12, 7), LastDay = new DateTime(2026, 12, 11), Status = "approved" };

        // Act: qabl ma tibda tamam, baad ma bdat la
        HolidayRules.CheckCancel(holiday, new DateTime(2026, 12, 1));
        var started = Assert.Throws<InvalidOperationException>(() => HolidayRules.CheckCancel(holiday, new DateTime(2026, 12, 8)));

        // Assert
        Assert.Equal("This holiday has already started", started.Message);
    }

    [Fact]
    public void CheckTransfer_WhenNotAllowed_Throws()
    {
        // Arrange: el naql kan maskur bil 2025, w el system owner fatahu min 1 January 2026
        settings.Add(new Setting { Name = "transfer_enabled", Value = 1m, ValidFrom = new DateTime(2026, 1, 1) });

        // wahad byibda shughl bi January 2027, fa ma elo schedule lissa
        var startsLater = new List<Schedule> { TestData.FullTime(new DateTime(2027, 1, 4)) };

        // Act: usbu wahad bas, w bas baad ma tibda shughl
        var off = Assert.Throws<InvalidOperationException>(() => HolidayRules.CheckTransfer(schedules, settings, requests, 37m, new DateTime(2025, 10, 15)));
        HolidayRules.CheckTransfer(schedules, settings, requests, 37m, new DateTime(2026, 10, 15));
        var tooMuch = Assert.Throws<ValidationException>(() => HolidayRules.CheckTransfer(schedules, settings, requests, 37.5m, new DateTime(2026, 10, 15)));
        var notStarted = Assert.Throws<InvalidOperationException>(() => HolidayRules.CheckTransfer(startsLater, settings, requests, 37m, new DateTime(2026, 10, 15)));

        // Assert
        Assert.Equal("Transfer is not allowed", off.Message);
        Assert.Equal("You can transfer at most 1 week", tooMuch.Message);
        Assert.Equal("You haven't started yet", notStarted.Message);
    }
}
