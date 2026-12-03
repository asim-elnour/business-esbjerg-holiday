using Infrastructure;

namespace Service.UnitTests;

public class BalanceTests
{
    private readonly User anna = TestData.Employee(new DateTime(2025, 9, 1));
    private readonly List<Schedule> schedules = new() { TestData.FullTime(new DateTime(2025, 9, 1)) };
    private readonly List<Setting> settings = TestData.Settings();
    private readonly List<DateTime> daysOff = new();
    private readonly List<HolidayRequest> requests = new();

    private decimal Balance(string account, DateTime date) =>
        HolidayRules.Balance(anna, schedules, settings, daysOff, requests, account, date);

    [Fact]
    public void Week_6_can_be_used_from_1_May_the_year_after()
    {
        Assert.Equal(0m, Balance(HolidayRules.Week6, new DateTime(2026, 4, 30)));
        Assert.Equal(12.33m, Balance(HolidayRules.Week6, new DateTime(2026, 5, 1)));
    }

    [Fact]
    public void Balance_is_earned_minus_taken_and_the_oldest_hours_go_first()
    {
        // el ithnein 7.5
        requests.Add(new HolidayRequest { Kind = "holiday", Account = HolidayRules.Weeks1To5, FirstDay = new DateTime(2026, 9, 7), LastDay = new DateTime(2026, 9, 7), Status = "approved" });

        // 13 shahr x 15.39, naqis 7.5
        Assert.Equal(192.60m, Balance(HolidayRules.Weeks1To5, new DateTime(2026, 9, 30)));

        // el yom ansaraf min el fatra el qadima: 184.70 - 7.5 = 177.20 la 31 December
        var expiries = HolidayRules.Expiries(anna, schedules, settings, daysOff, requests, HolidayRules.Weeks1To5, new DateTime(2026, 10, 15));
        Assert.Equal(new List<Expiry> { new(new DateTime(2026, 12, 31), 177.20m), new(new DateTime(2027, 12, 31), 184.70m) }, expiries);

        // baad 31 December el 177.20 biruhu, w bidall bas el fatra el jdida
        Assert.Equal(61.57m, Balance(HolidayRules.Weeks1To5, new DateTime(2027, 1, 1)));
    }

    [Fact]
    public void A_schedule_change_keeps_the_number_of_days()
    {
        // 3 shuhur full time = 46.18 saat = 6.24 ayyam (7.4 el yom)
        // min 1 December part time, 6 el yom: 6.24 x 6 = 37.44
        schedules.Add(TestData.PartTime(new DateTime(2025, 12, 1)));

        Assert.Equal(46.18m, Balance(HolidayRules.Weeks1To5, new DateTime(2025, 11, 30)));
        Assert.Equal(37.44m, Balance(HolidayRules.Weeks1To5, new DateTime(2025, 12, 1)));
    }
}
