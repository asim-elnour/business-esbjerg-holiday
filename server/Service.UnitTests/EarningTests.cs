using Infrastructure;

namespace Service.UnitTests;

public class EarningTests
{
    private readonly List<Setting> settings = TestData.Settings();
    private readonly List<Schedule> fullTime = new() { TestData.FullTime(new DateTime(2025, 1, 6)) };
    private readonly List<Schedule> partTime = new() { TestData.PartTime(new DateTime(2025, 1, 6)) };
    private readonly User anna = TestData.Employee(new DateTime(2025, 1, 6));

    private decimal Earned(User user, List<Schedule> schedules, string account, int year, int month) =>
        Math.Round(HolidayRules.EarnedInMonth(user, schedules, settings, account, year, month), 2);

    [Fact]
    public void Earns_by_the_hours_worked_and_the_settings_of_that_time()
    {
        // full time w part time fi October 2026
        Assert.Equal(15.39m, Earned(anna, fullTime, HolidayRules.Weeks1To5, 2026, 10));
        Assert.Equal(3.08m, Earned(anna, fullTime, HolidayRules.Week6, 2026, 10));
        Assert.Equal(12.48m, Earned(anna, partTime, HolidayRules.Weeks1To5, 2026, 10));
        Assert.Equal(2.50m, Earned(anna, partTime, HolidayRules.Week6, 2026, 10));

        // settings jdida bil 2027 ma bighayyru el madi
        settings.Add(new Setting { Name = "weeks1to5_days_per_month", Value = 2.16m, ValidFrom = new DateTime(2027, 9, 1) });
        settings.Add(new Setting { Name = "week6_enabled", Value = 0m, ValidFrom = new DateTime(2027, 1, 1) });

        Assert.Equal(15.39m, Earned(anna, fullTime, HolidayRules.Weeks1To5, 2026, 9));
        Assert.Equal(15.98m, Earned(anna, fullTime, HolidayRules.Weeks1To5, 2027, 9));
        Assert.Equal(0m, Earned(anna, fullTime, HolidayRules.Week6, 2027, 10));
    }

    [Fact]
    public void Starting_or_leaving_mid_month_earns_for_the_exact_days()
    {
        var newPerson = TestData.Employee(new DateTime(2026, 9, 21));
        var leaving = TestData.Employee(new DateTime(2025, 1, 6), new DateTime(2026, 10, 10));

        Assert.Equal(5.13m, Earned(newPerson, fullTime, HolidayRules.Weeks1To5, 2026, 9));
        Assert.Equal(1.03m, Earned(newPerson, fullTime, HolidayRules.Week6, 2026, 9));
        Assert.Equal(1.03m, Earned(leaving, fullTime, HolidayRules.Week6, 2026, 10));
        Assert.Equal(0m, Earned(leaving, fullTime, HolidayRules.Week6, 2026, 11));
    }
}
