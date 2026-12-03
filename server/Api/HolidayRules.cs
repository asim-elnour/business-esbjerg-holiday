using Api.Data;

namespace Api;

public static class HolidayRules
{
    public const string Weeks1To5 = "weeks1to5";
    public const string Week6 = "week6";

    public static decimal HoursOn(Schedule schedule, DayOfWeek day)
    {
        var (from, to) = day switch
        {
            DayOfWeek.Monday => (schedule.MondayFrom, schedule.MondayTo),
            DayOfWeek.Tuesday => (schedule.TuesdayFrom, schedule.TuesdayTo),
            DayOfWeek.Wednesday => (schedule.WednesdayFrom, schedule.WednesdayTo),
            DayOfWeek.Thursday => (schedule.ThursdayFrom, schedule.ThursdayTo),
            DayOfWeek.Friday => (schedule.FridayFrom, schedule.FridayTo),
            _ => (null, null)
        };

        // el weekend aw yom bidun shughl = 0
        if (from == null || to == null) return 0;

        return (decimal)(to.Value - from.Value).TotalHours;
    }

    public static decimal WeeklyHours(Schedule schedule)
    {
        return HoursOn(schedule, DayOfWeek.Monday)
               + HoursOn(schedule, DayOfWeek.Tuesday)
               + HoursOn(schedule, DayOfWeek.Wednesday)
               + HoursOn(schedule, DayOfWeek.Thursday)
               + HoursOn(schedule, DayOfWeek.Friday);
    }

    // akhir schedule bada qabl aw fi hadha el yom
    public static Schedule? ScheduleOn(List<Schedule> schedules, DateTime day)
    {
        return schedules.Where(s => s.ValidFrom <= day).MaxBy(s => s.ValidFrom);
    }

    // ma bnghayyer el madi: kol qeema elha tarikh bidaya
    public static decimal SettingOn(List<Setting> settings, string name, DateTime day)
    {
        var setting = settings.Where(s => s.Name == name && s.ValidFrom <= day).MaxBy(s => s.ValidFrom);

        return setting?.Value ?? throw new InvalidOperationException($"No setting {name} on {day:yyyy-MM-dd}");
    }

    public static decimal DayCost(List<Schedule> schedules, List<DateTime> daysOff, DateTime day)
    {
        // el ijazat el rasmiya ma btkallef shi, wel weekend 0 min el schedule
        if (daysOff.Contains(day.Date)) return 0;

        var schedule = ScheduleOn(schedules, day);
        if (schedule == null) return 0;

        return HoursOn(schedule, day.DayOfWeek);
    }

    public static decimal EarnedInMonth(User user, List<Schedule> schedules, List<Setting> settings, string account, int year, int month)
    {
        var firstOfMonth = new DateTime(year, month, 1);
        var daysInMonth = DateTime.DaysInMonth(year, month);
        var lastOfMonth = firstOfMonth.AddDays(daysInMonth - 1);

        if (account == Week6 && SettingOn(settings, "week6_enabled", firstOfMonth) == 0) return 0;

        // qaddeish min el usbu btiksab kol shahr: 2.08 / 5 aw 3.083 / 37
        var weeksPerMonth = account == Weeks1To5
            ? SettingOn(settings, "weeks1to5_days_per_month", firstOfMonth) / 5
            : SettingOn(settings, "week6_hours_per_month", firstOfMonth) / SettingOn(settings, "full_time_hours", firstOfMonth);

        // bas el ayyam elli kan fiha bishtghel
        var from = user.FirstDay > firstOfMonth ? user.FirstDay : firstOfMonth;
        var to = user.LastDay < lastOfMonth ? user.LastDay.Value : lastOfMonth;
        if (from > to) return 0;

        // shahr kamel = el qeema kamle, nuss shahr = bil yom, kol yom 1/30
        var wholeMonth = from == firstOfMonth && to == lastOfMonth;
        var dayShare = wholeMonth ? 1m / daysInMonth : 1m / 30;

        decimal earned = 0;
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            var schedule = ScheduleOn(schedules, day);
            if (schedule == null) continue;

            // part time byiksab aqall ashan saato bil usbu aqall
            earned += weeksPerMonth * WeeklyHours(schedule) * dayShare;
        }

        return earned;
    }

    public static Period PeriodFor(string account, int year) => throw new NotImplementedException();

    public static List<Period> UsableOn(string account, DateTime day) => throw new NotImplementedException();

    public static List<LedgerLine> Ledger(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<DateTime> holidayDays, string account, DateTime until) => throw new NotImplementedException();

    public static decimal Balance(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<DateTime> holidayDays, string account, DateTime date) => throw new NotImplementedException();

    public static List<Expiry> Expiries(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<DateTime> holidayDays, string account, DateTime today) => throw new NotImplementedException();
}

public record Period(DateTime EarnFrom, DateTime EarnTo, DateTime UseFrom, DateTime UseTo);

public record LedgerLine(DateTime Date, string Kind, decimal Hours, DateTime Expires);

public record Expiry(DateTime Date, decimal HoursLeft);
