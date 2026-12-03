using Api.Data;

namespace Api.Tests;

public class BalanceTests
{
    private readonly User anna = TestData.Employee(new DateTime(2025, 9, 1));
    private readonly List<Schedule> schedules = new() { TestData.FullTime(new DateTime(2025, 9, 1)) };
    private readonly List<Setting> settings = TestData.Settings();
    private readonly List<DateTime> daysOff = new();
    private readonly List<DateTime> holidayDays = new();

    private decimal Balance(string account, DateTime date) =>
        HolidayRules.Balance(anna, schedules, settings, daysOff, holidayDays, account, date);

    private List<LedgerLine> Ledger(string account, DateTime until) =>
        HolidayRules.Ledger(anna, schedules, settings, daysOff, holidayDays, account, until);

    [Fact]
    public void One_month_gives_15_39_hours()
    {
        Assert.Equal(15.39m, Balance(HolidayRules.Weeks1To5, new DateTime(2025, 9, 30)));
    }

    [Fact]
    public void Balance_is_earned_minus_days_taken()
    {
        holidayDays.Add(new DateTime(2026, 2, 2)); // el ithnein 7.5
        holidayDays.Add(new DateTime(2026, 2, 6)); // el jumaa 7

        Assert.Equal(93.24m, Balance(HolidayRules.Weeks1To5, new DateTime(2026, 3, 31)));
    }

    [Fact]
    public void A_future_date_counts_the_months_until_then()
    {
        Assert.Equal(230.88m, Balance(HolidayRules.Weeks1To5, new DateTime(2026, 12, 1)));
    }

    [Fact]
    public void Week_6_can_be_used_from_1_May_the_year_after()
    {
        Assert.Equal(0m, Balance(HolidayRules.Week6, new DateTime(2026, 4, 30)));
        Assert.Equal(12.33m, Balance(HolidayRules.Week6, new DateTime(2026, 5, 1)));
    }

    [Fact]
    public void The_oldest_hours_are_spent_first()
    {
        holidayDays.Add(new DateTime(2026, 9, 7));

        var spent = Ledger(HolidayRules.Weeks1To5, new DateTime(2026, 9, 30)).Single(l => l.Kind == "spent");

        Assert.Equal(new DateTime(2026, 12, 31), spent.Expires);
    }

    [Fact]
    public void Hours_not_used_in_time_expire()
    {
        var lines = Ledger(HolidayRules.Weeks1To5, new DateTime(2027, 1, 1));
        var expired = lines.Single(l => l.Kind == "expired");

        Assert.Equal(-184.70m, Math.Round(expired.Hours, 2));
        Assert.Equal(61.57m, Balance(HolidayRules.Weeks1To5, new DateTime(2027, 1, 1)));
    }

    [Fact]
    public void Shows_when_hours_expire_and_what_is_left_then()
    {
        holidayDays.Add(new DateTime(2026, 9, 7));

        var expiries = HolidayRules.Expiries(anna, schedules, settings, daysOff, holidayDays, HolidayRules.Weeks1To5, new DateTime(2026, 10, 15));

        Assert.Equal(2, expiries.Count);
        Assert.Equal(new Expiry(new DateTime(2026, 12, 31), 177.20m), expiries[0]);
        Assert.Equal(new Expiry(new DateTime(2027, 12, 31), 184.70m), expiries[1]);
    }
}
