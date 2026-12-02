using Api.Data;

namespace Api.Tests;

public class EarningTests
{
    private readonly List<Setting> settings = TestData.Settings();
    private readonly List<Schedule> fullTime = new() { TestData.FullTime(new DateTime(2025, 1, 6)) };
    private readonly User anna = TestData.Employee(new DateTime(2025, 1, 6));

    [Fact]
    public void Full_time_earns_15_39_hours_a_month_for_weeks_1_to_5()
    {
        var earned = HolidayRules.EarnedInMonth(anna, fullTime, settings, HolidayRules.Weeks1To5, 2026, 10);

        Assert.Equal(15.39m, Math.Round(earned, 2));
    }

    [Fact]
    public void Full_time_earns_3_08_hours_a_month_for_week_6()
    {
        var earned = HolidayRules.EarnedInMonth(anna, fullTime, settings, HolidayRules.Week6, 2026, 10);

        Assert.Equal(3.08m, Math.Round(earned, 2));
    }

    [Fact]
    public void Part_time_earns_less()
    {
        var partTime = new List<Schedule> { TestData.PartTime(new DateTime(2025, 1, 6)) };

        var weeks1To5 = HolidayRules.EarnedInMonth(anna, partTime, settings, HolidayRules.Weeks1To5, 2026, 10);
        var week6 = HolidayRules.EarnedInMonth(anna, partTime, settings, HolidayRules.Week6, 2026, 10);

        Assert.Equal(12.48m, Math.Round(weeks1To5, 2));
        Assert.Equal(2.50m, Math.Round(week6, 2));
    }

    [Fact]
    public void Starting_mid_month_earns_for_the_exact_days()
    {
        var newPerson = TestData.Employee(new DateTime(2026, 9, 21));

        var weeks1To5 = HolidayRules.EarnedInMonth(newPerson, fullTime, settings, HolidayRules.Weeks1To5, 2026, 9);
        var week6 = HolidayRules.EarnedInMonth(newPerson, fullTime, settings, HolidayRules.Week6, 2026, 9);

        Assert.Equal(5.13m, Math.Round(weeks1To5, 2));
        Assert.Equal(1.03m, Math.Round(week6, 2));
    }

    [Fact]
    public void Leaving_stops_earning_on_the_last_day()
    {
        var leaving = TestData.Employee(new DateTime(2025, 1, 6), new DateTime(2026, 10, 10));

        var october = HolidayRules.EarnedInMonth(leaving, fullTime, settings, HolidayRules.Week6, 2026, 10);
        var november = HolidayRules.EarnedInMonth(leaving, fullTime, settings, HolidayRules.Week6, 2026, 11);

        Assert.Equal(1.03m, Math.Round(october, 2));
        Assert.Equal(0m, november);
    }

    [Fact]
    public void A_new_rate_does_not_change_the_past()
    {
        settings.Add(new Setting { Name = "weeks1to5_days_per_month", Value = 2.16m, ValidFrom = new DateTime(2027, 9, 1) });

        var old = HolidayRules.EarnedInMonth(anna, fullTime, settings, HolidayRules.Weeks1To5, 2026, 9);
        var changed = HolidayRules.EarnedInMonth(anna, fullTime, settings, HolidayRules.Weeks1To5, 2027, 9);

        Assert.Equal(15.39m, Math.Round(old, 2));
        Assert.Equal(15.98m, Math.Round(changed, 2));
    }

    [Fact]
    public void Week_6_switched_off_earns_nothing()
    {
        settings.Add(new Setting { Name = "week6_enabled", Value = 0m, ValidFrom = new DateTime(2026, 1, 1) });

        var earned = HolidayRules.EarnedInMonth(anna, fullTime, settings, HolidayRules.Week6, 2026, 10);

        Assert.Equal(0m, earned);
    }
}
