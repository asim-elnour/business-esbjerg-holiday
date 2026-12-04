using Infrastructure;

namespace Service.UnitTests;

public static class TestData
{
    // full time zay Business Esbjerg: el ithnein lal khamis 7.5, el jumaa 7
    public static Schedule FullTime(DateTime validFrom) => new()
    {
        ValidFrom = validFrom,
        MondayFrom = new TimeSpan(8, 0, 0), MondayTo = new TimeSpan(15, 30, 0),
        TuesdayFrom = new TimeSpan(8, 0, 0), TuesdayTo = new TimeSpan(15, 30, 0),
        WednesdayFrom = new TimeSpan(8, 0, 0), WednesdayTo = new TimeSpan(15, 30, 0),
        ThursdayFrom = new TimeSpan(8, 0, 0), ThursdayTo = new TimeSpan(15, 30, 0),
        FridayFrom = new TimeSpan(8, 0, 0), FridayTo = new TimeSpan(15, 0, 0)
    };

    // part time: 6 saat kol yom, 30 bil usbu
    public static Schedule PartTime(DateTime validFrom) => new()
    {
        ValidFrom = validFrom,
        MondayFrom = new TimeSpan(8, 0, 0), MondayTo = new TimeSpan(14, 0, 0),
        TuesdayFrom = new TimeSpan(8, 0, 0), TuesdayTo = new TimeSpan(14, 0, 0),
        WednesdayFrom = new TimeSpan(8, 0, 0), WednesdayTo = new TimeSpan(14, 0, 0),
        ThursdayFrom = new TimeSpan(8, 0, 0), ThursdayTo = new TimeSpan(14, 0, 0),
        FridayFrom = new TimeSpan(8, 0, 0), FridayTo = new TimeSpan(14, 0, 0)
    };

    public static List<Setting> Settings() => new List<Setting>
    {
        new() { Name = "weeks1to5_days_per_month", Value = 2.08m, ValidFrom = new DateTime(2020, 1, 1) },
        new() { Name = "week6_hours_per_month", Value = 3.083m, ValidFrom = new DateTime(2020, 1, 1) },
        new() { Name = "full_time_hours", Value = 37m, ValidFrom = new DateTime(2020, 1, 1) },
        new() { Name = "week6_enabled", Value = 1m, ValidFrom = new DateTime(2020, 1, 1) },
        new() { Name = "notice_main_months", Value = 3m, ValidFrom = new DateTime(2020, 1, 1) },
        new() { Name = "notice_other_months", Value = 1m, ValidFrom = new DateTime(2020, 1, 1) },
        new() { Name = "main_holiday_days", Value = 15m, ValidFrom = new DateTime(2020, 1, 1) },
        new() { Name = "transfer_enabled", Value = 0m, ValidFrom = new DateTime(2020, 1, 1) }
    };

    public static User Employee(DateTime firstDay, DateTime? lastDay = null) => new()
    {
        Email = "anna@businessesbjerg.com",
        Name = "Anna",
        PasswordHash = "x",
        Role = "employee",
        FirstDay = firstDay,
        LastDay = lastDay
    };
}
