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

    // ferie 1-5: btiksab sep la aug, w btisrif la akhir dec el sana el jaya
    // el usbu el sadis: btiksab jan la dec, w btisrif min may la april baadha
    public static Period PeriodFor(string account, int year)
    {
        if (account == Weeks1To5)
            return new Period(new DateTime(year, 9, 1), new DateTime(year + 1, 8, 31), new DateTime(year, 9, 1), new DateTime(year + 1, 12, 31));

        return new Period(new DateTime(year, 1, 1), new DateTime(year, 12, 31), new DateTime(year + 1, 5, 1), new DateTime(year + 2, 4, 30));
    }

    public static List<Period> UsableOn(string account, DateTime day)
    {
        var usable = new List<Period>();
        for (var year = day.Year - 2; year <= day.Year; year++)
        {
            var period = PeriodFor(account, year);
            if (period.UseFrom <= day && day <= period.UseTo) usable.Add(period);
        }

        return usable;
    }

    // ma bnkhazzen el lines, bnhsibhom kol marra min el schedules wel ayyam
    public static List<LedgerLine> Ledger(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<DateTime> holidayDays, string account, DateTime until)
    {
        var periods = new List<Period>();
        for (var year = user.FirstDay.Year - 1; year <= until.Year; year++)
        {
            var period = PeriodFor(account, year);
            if (period.EarnTo >= user.FirstDay && period.EarnFrom <= until) periods.Add(period);
        }

        var lines = new List<LedgerLine>();

        // earned: kol shahr binzal fi akhir el shahr
        foreach (var period in periods)
        {
            for (var month = period.EarnFrom; month < period.EarnTo; month = month.AddMonths(1))
            {
                var endOfMonth = month.AddMonths(1).AddDays(-1);
                if (endOfMonth > until) break;

                var hours = EarnedInMonth(user, schedules, settings, account, month.Year, month.Month);
                if (hours > 0) lines.Add(new LedgerLine(endOfMonth, "earned", hours, period.UseTo));
            }
        }

        // spent: el saat el aqdam awwal, w iza khilsu kollhom bisir dain bil fatra el jdida
        foreach (var day in holidayDays.Where(d => d <= until).Order())
        {
            var cost = DayCost(schedules, daysOff, day);
            var usable = periods.Where(p => p.UseFrom <= day && day <= p.UseTo).OrderBy(p => p.UseTo).ToList();
            if (cost == 0 || usable.Count == 0) continue;

            foreach (var period in usable)
            {
                var left = lines.Where(l => l.Expires == period.UseTo && l.Date <= day).Sum(l => l.Hours);
                var take = Math.Min(cost, Math.Max(left, 0));
                if (take == 0) continue;

                lines.Add(new LedgerLine(day, "spent", -take, period.UseTo));
                cost -= take;
            }

            if (cost > 0) lines.Add(new LedgerLine(day, "spent", -cost, usable.Last().UseTo));
        }

        // expired: elli ma ansaraf la akhir el fatra biruh
        foreach (var period in periods.Where(p => p.UseTo <= until))
        {
            var left = lines.Where(l => l.Expires == period.UseTo).Sum(l => l.Hours);
            if (left > 0) lines.Add(new LedgerLine(period.UseTo, "expired", -left, period.UseTo));
        }

        return lines.OrderBy(l => l.Date).ToList();
    }

    // el saldo: bas el saat elli mumkin tisrifha fi hadha el yom
    public static decimal Balance(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<DateTime> holidayDays, string account, DateTime date)
    {
        var lines = Ledger(user, schedules, settings, daysOff, holidayDays, account, date);
        var usable = UsableOn(account, date);

        var balance = lines.Where(l => usable.Any(p => p.UseTo == l.Expires)).Sum(l => l.Hours);
        return Math.Round(balance, 2);
    }

    // imta btikhlas kol fatra, w qaddeish byidall fiha saat
    public static List<Expiry> Expiries(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<DateTime> holidayDays, string account, DateTime today)
    {
        var expiries = new List<Expiry>();
        foreach (var period in UsableOn(account, today))
        {
            var lines = Ledger(user, schedules, settings, daysOff, holidayDays, account, period.UseTo);
            var left = lines.Where(l => l.Expires == period.UseTo && l.Kind != "expired").Sum(l => l.Hours);
            expiries.Add(new Expiry(period.UseTo, Math.Round(left, 2)));
        }

        return expiries;
    }

    public static List<DateTime> Days(DateTime firstDay, DateTime lastDay) => throw new NotImplementedException();

    public static decimal RequestHours(List<Schedule> schedules, List<DateTime> daysOff, DateTime firstDay, DateTime lastDay) => throw new NotImplementedException();

    public static List<DateTime> HolidayDays(List<HolidayRequest> requests, string account) => throw new NotImplementedException();

    public static void CheckRequest(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime firstDay, DateTime lastDay) => throw new NotImplementedException();

    public static List<string> Warnings(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime firstDay, DateTime lastDay, DateTime askedOn) => throw new NotImplementedException();
}

public record Period(DateTime EarnFrom, DateTime EarnTo, DateTime UseFrom, DateTime UseTo);

public record LedgerLine(DateTime Date, string Kind, decimal Hours, DateTime Expires);

public record Expiry(DateTime Date, decimal HoursLeft);
