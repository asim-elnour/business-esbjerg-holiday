using Api.Data;

namespace Api;

public static class HolidayRules
{
    public const string Weeks1To5 = "weeks1to5";
    public const string Week6 = "week6";

    public static decimal HoursOn(Schedule schedule, DayOfWeek day) => throw new NotImplementedException();

    public static decimal WeeklyHours(Schedule schedule) => throw new NotImplementedException();

    public static Schedule? ScheduleOn(List<Schedule> schedules, DateTime day) => throw new NotImplementedException();

    public static decimal SettingOn(List<Setting> settings, string name, DateTime day) => throw new NotImplementedException();

    public static decimal DayCost(List<Schedule> schedules, List<DateTime> daysOff, DateTime day) => throw new NotImplementedException();

    public static decimal EarnedInMonth(User user, List<Schedule> schedules, List<Setting> settings, string account, int year, int month) => throw new NotImplementedException();
}
