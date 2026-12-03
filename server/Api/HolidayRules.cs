using System.ComponentModel.DataAnnotations;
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
    public static List<LedgerLine> Ledger(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime until)
    {
        var holidayDays = HolidayDays(requests, account);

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
            if (cost == 0) continue;

            // kol yom elo fatra, hatta law ma kasab fiha shi, ashan ma yruh yom bala hsab
            var usable = UsableOn(account, day);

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
    public static decimal Balance(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime date)
    {
        var lines = Ledger(user, schedules, settings, daysOff, requests, account, date);
        var usable = UsableOn(account, date);

        var balance = lines.Where(l => usable.Any(p => p.UseTo == l.Expires)).Sum(l => l.Hours);
        return Math.Round(balance, 2);
    }

    // imta btikhlas kol fatra, w qaddeish byidall fiha saat
    public static List<Expiry> Expiries(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime today)
    {
        var expiries = new List<Expiry>();
        foreach (var period in UsableOn(account, today))
        {
            var lines = Ledger(user, schedules, settings, daysOff, requests, account, period.UseTo);
            var left = lines.Where(l => l.Expires == period.UseTo && l.Kind != "expired").Sum(l => l.Hours);
            expiries.Add(new Expiry(period.UseTo, Math.Round(left, 2)));
        }

        return expiries;
    }

    // kol el ayyam min el awwal lal akher, hatta el weekend
    public static List<DateTime> Days(DateTime firstDay, DateTime lastDay)
    {
        var days = new List<DateTime>();
        for (var day = firstDay; day <= lastDay; day = day.AddDays(1)) days.Add(day);

        return days;
    }

    // ijaza bil ayyam el kamle: kol yom bikallef saat yomo min el schedule
    public static decimal RequestHours(List<Schedule> schedules, List<DateTime> daysOff, DateTime firstDay, DateTime lastDay)
    {
        return Days(firstDay, lastDay).Sum(day => DayCost(schedules, daysOff, day));
    }

    // el talab el mustanna kaman bihjiz saat, bas el marfud ma bihsab
    public static List<DateTime> HolidayDays(List<HolidayRequest> requests, string account)
    {
        // Distinct: iza el talab mahfuz aslan w zidnah marra tanya, ma bnhsib ayyamo marten
        return requests
            .Where(r => r.Kind == "holiday" && r.Account == account && (r.Status == "waiting" || r.Status == "approved"))
            .SelectMany(r => Days(r.FirstDay!.Value, r.LastDay!.Value))
            .Distinct()
            .ToList();
    }

    public static void CheckRequest(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime firstDay, DateTime lastDay)
    {
        if (lastDay < firstDay) throw new ValidationException("The last day is before the first day");

        if (RequestHours(schedules, daysOff, firstDay, lastDay) == 0) throw new ValidationException("There are no working days in these dates");

        // nafs el yom ma bintalab marten, hatta min el hsab el tani
        var booked = HolidayDays(requests, Weeks1To5).Concat(HolidayDays(requests, Week6));
        if (booked.Any(d => d >= firstDay && d <= lastDay)) throw new ValidationException("Some of these days are already asked for");

        var withNew = WithNew(requests, account, firstDay, lastDay);

        // ferie 1-5 btinzal la -1 usbu bas, wel usbu el sadis ma binzal taht el 0
        var lowest = account == Weeks1To5 ? -WeeklyHours(ScheduleOn(schedules, lastDay)!) : 0;

        // bnfhas kol yom min hon w jay, ashan el talabat elli baadu kaman
        foreach (var day in HolidayDays(withNew, account).Where(d => d >= firstDay))
        {
            if (Balance(user, schedules, settings, daysOff, withNew, account, day) < lowest)
                throw new ValidationException("Not enough hours");
        }

        // fi 31 August lazem el saldo ykun 0 aw aktar
        if (account == Weeks1To5)
        {
            var august31 = new DateTime(lastDay.Month <= 8 ? lastDay.Year : lastDay.Year + 1, 8, 31);
            if (Balance(user, schedules, settings, daysOff, withNew, account, august31) < 0)
                throw new ValidationException("The balance can't be below 0 on 31 August");
        }
    }

    // tahzirat lal muhasib bas, hu biqarrer
    public static List<string> Warnings(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime firstDay, DateTime lastDay, DateTime askedOn)
    {
        var warnings = new List<string>();

        // ijazat el seif (May la September) bidha 3 shuhur, el baqi shahr
        var summer = account == Weeks1To5 && firstDay.Month >= 5 && firstDay.Month <= 9;
        var noticeMonths = SettingOn(settings, summer ? "notice_main_months" : "notice_other_months", firstDay);
        if (firstDay < askedOn.AddMonths((int)noticeMonths)) warnings.Add("Short notice");

        // el usbu el sadis bas bihtaj notice
        if (account != Weeks1To5) return warnings;

        // el ayyam el baqya ahsan tkun 5 ayyam wara baad
        var workingDays = Days(firstDay, lastDay).Count(d => DayCost(schedules, daysOff, d) > 0);
        if (workingDays < 5) warnings.Add("Less than 5 days in a row");

        // lazem yidall saat la 3 asabi fil seif: el saldo fi akhir el seif, w nirja el ayyam elli mahjuza fil seif
        var summerStart = new DateTime(firstDay.Month <= 9 ? firstDay.Year : firstDay.Year + 1, 5, 1);
        var summerEnd = new DateTime(summerStart.Year, 9, 30);
        var withNew = WithNew(requests, account, firstDay, lastDay);
        var bookedInSummer = HolidayDays(withNew, account).Where(d => d >= summerStart && d <= summerEnd).Sum(d => DayCost(schedules, daysOff, d));
        var forSummer = Balance(user, schedules, settings, daysOff, withNew, account, summerEnd) + bookedInSummer;
        var needed = SettingOn(settings, "main_holiday_days", summerStart) / 5 * WeeklyHours(ScheduleOn(schedules, lastDay)!);
        if (forSummer < needed) warnings.Add("Too few hours left for the summer holiday");

        return warnings;
    }

    // el talab el jdid ka innu mahfuz, ashan nshuf el saldo baado
    private static List<HolidayRequest> WithNew(List<HolidayRequest> requests, string account, DateTime firstDay, DateTime lastDay)
    {
        var newRequest = new HolidayRequest { Kind = "holiday", Account = account, FirstDay = firstDay, LastDay = lastDay, Status = "waiting" };
        return requests.Append(newRequest).ToList();
    }

    public static void CheckCancel(HolidayRequest holiday, DateTime today) => throw new NotImplementedException();

    public static void CheckTransfer(List<Schedule> schedules, List<Setting> settings, List<HolidayRequest> requests, decimal hours, DateTime today) => throw new NotImplementedException();
}

public record Period(DateTime EarnFrom, DateTime EarnTo, DateTime UseFrom, DateTime UseTo);

public record LedgerLine(DateTime Date, string Kind, decimal Hours, DateTime Expires);

public record Expiry(DateTime Date, decimal HoursLeft);
