using Infrastructure;

namespace Service.UnitTests;

public class DayCostTests
{
    // full time min January, w part time min 2 November
    private readonly List<Schedule> schedules = new() { TestData.FullTime(new DateTime(2026, 1, 5)), TestData.PartTime(new DateTime(2026, 11, 2)) };
    private readonly List<DateTime> daysOff = new() { new DateTime(2026, 12, 24) };

    [Fact]
    public void A_day_costs_the_hours_of_that_day_in_the_schedule()
    {
        // el thulatha 7.5, el jumaa 7, el sabt 0
        Assert.Equal(7.5m, HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 10, 27)));
        Assert.Equal(7m, HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 10, 30)));
        Assert.Equal(0m, HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 10, 31)));

        // baad 2 November el part time: 6 saat
        Assert.Equal(6m, HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 11, 3)));

        // el ijaza el rasmiya ma btkallef shi
        Assert.Equal(0m, HolidayRules.DayCost(schedules, daysOff, new DateTime(2026, 12, 24)));
    }
}
