using Api.Data;

namespace Api.Tests;

public class DayCostTests
{
    private readonly List<Schedule> schedules = new() { TestData.FullTime(new DateTime(2026, 1, 5)) };
    private readonly List<DateTime> daysOff = new() { new DateTime(2026, 12, 24) };

    [Fact]
    public void Tuesday_costs_7_5_hours()
    {
        var cost = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 12, 1));

        Assert.Equal(7.5m, cost);
    }

    [Fact]
    public void Friday_costs_7_hours()
    {
        var cost = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 12, 4));

        Assert.Equal(7m, cost);
    }

    [Fact]
    public void Saturday_costs_nothing()
    {
        var cost = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 12, 5));

        Assert.Equal(0m, cost);
    }

    [Fact]
    public void A_day_off_costs_nothing()
    {
        var cost = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 12, 24));

        Assert.Equal(0m, cost);
    }

    [Fact]
    public void Uses_the_schedule_from_that_day()
    {
        schedules.Add(TestData.PartTime(new DateTime(2026, 11, 2)));

        var before = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 10, 27));
        var after = HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 11, 3));

        Assert.Equal(7.5m, before);
        Assert.Equal(6m, after);
    }
}
