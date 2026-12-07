using System.ComponentModel.DataAnnotations;
using Infrastructure;

namespace Service;

public static class HolidayRules
{
    public const string Weeks1To5 = "weeks1to5";
    public const string Week6 = "week6";

    // nafs el kalimat elli bil database, maktuba hon marra wahde bas
    public const string Holiday = "holiday";
    public const string Cancel = "cancel";
    public const string Transfer = "transfer";
    public const string Waiting = "waiting";
    public const string Approved = "approved";
    public const string Declined = "declined";
    public const string Cancelled = "cancelled";

    // el ledger byiktobha marra w byqarenha marten, fa maktube hon marra wahde
    public const string Expired = "expired";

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

        // setting naqsa ghalat bil system mish min el user, fa 500 w btinsajjal bil log
        return setting?.Value ?? throw new Exception($"No setting {name} on {day:yyyy-MM-dd}");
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

        // el sana btikmal bil qeyam elli bdat fiha, w ay taghyir byibda min el sana el jaya
        var yearStart = PeriodFor(account, EarningYear(account, firstOfMonth)).EarnFrom;

        if (account == Week6 && SettingOn(settings, "week6_enabled", yearStart) == 0) return 0;

        // qaddeish min el usbu btiksab kol shahr: 2.08 / 5 aw 3.083 / 37
        var weeksPerMonth = account == Weeks1To5
            ? SettingOn(settings, "weeks1to5_days_per_month", yearStart) / 5
            : SettingOn(settings, "week6_hours_per_month", yearStart) / SettingOn(settings, "full_time_hours", yearStart);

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

    // sanat ferie 1-5 btibda fi September, w sanat el usbu el sadis fi January
    public static int EarningYear(string account, DateTime day)
    {
        return account == Weeks1To5 && day.Month < 9 ? day.Year - 1 : day.Year;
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

    // ma bnkhazzen el lines, bnhsibhom kol marra min el schedules wel talabat
    public static List<LedgerLine> Ledger(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime until)
    {
        var holidayDays = HolidayDays(requests, account);
        var transfers = requests.Where(r => r.Kind == Transfer && r.Account == account && r.Status == Approved).ToList();
        var lines = new List<LedgerLine>();

        // bnimshi ala el calendar yom yom, w kol yom bnaamal elli bisir fih bil tartib
        for (var day = user.FirstDay; day <= until; day = day.AddDays(1))
        {
            // converted: schedule jdid, adad el ayyam byidall nafso w el saat btitghayyar
            var before = ScheduleOn(schedules, day.AddDays(-1));
            var now = ScheduleOn(schedules, day);
            if (before != null && now != null && before != now)
            {
                foreach (var expires in lines.Where(l => l.Expires >= day).Select(l => l.Expires).Distinct().ToList())
                {
                    var left = lines.Where(l => l.Expires == expires).Sum(l => l.Hours);
                    if (left != 0) lines.Add(new LedgerLine(day, "converted", left * DayLength(now) / DayLength(before) - left, expires));
                }
            }

            // earned: akhir kol shahr, la fatrat santo
            if (day.AddDays(1).Day == 1)
            {
                var hours = EarnedInMonth(user, schedules, settings, account, day.Year, day.Month);
                if (hours > 0) lines.Add(new LedgerLine(day, "earned", hours, PeriodFor(account, EarningYear(account, day)).UseTo));
            }

            // spent: el saat el aqdam awwal, w iza khilsu kollhom bisir dain bil fatra el jdida
            var cost = holidayDays.Contains(day) ? DayCost(schedules, daysOff, day) : 0;
            if (cost > 0)
            {
                // kol yom elo fatra, hatta law ma kasab fiha shi, ashan ma yruh yom bala hsab
                var usable = UsableOn(account, day);
                foreach (var period in usable)
                {
                    var left = lines.Where(l => l.Expires == period.UseTo).Sum(l => l.Hours);
                    var take = Math.Min(cost, Math.Max(left, 0));
                    if (take == 0) continue;

                    lines.Add(new LedgerLine(day, "spent", -take, period.UseTo));
                    cost -= take;
                }

                if (cost > 0) lines.Add(new LedgerLine(day, "spent", -cost, usable.Last().UseTo));
            }

            // akhir el fatra: el manqul byruh lal fatra el jaya, w el baqi biruh
            foreach (var period in UsableOn(account, day).Where(p => p.UseTo == day))
            {
                var next = PeriodFor(account, period.EarnFrom.Year + 1);
                foreach (var transfer in transfers.Where(t => TransferFrom(t.AskedAt.Date) == period))
                {
                    var left = lines.Where(l => l.Expires == period.UseTo).Sum(l => l.Hours);
                    var moved = Math.Min(transfer.Hours ?? 0, Math.Max(left, 0));
                    if (moved == 0) continue;

                    lines.Add(new LedgerLine(day, "transferred", -moved, period.UseTo));
                    lines.Add(new LedgerLine(day, "transferred", moved, next.UseTo));
                }

                var rest = lines.Where(l => l.Expires == period.UseTo).Sum(l => l.Hours);
                if (rest > 0) lines.Add(new LedgerLine(day, Expired, -rest, period.UseTo));
            }
        }

        return lines;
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
            var left = lines.Where(l => l.Expires == period.UseTo && l.Kind != Expired).Sum(l => l.Hours);
            expiries.Add(new Expiry(period.UseTo, Math.Round(left, 2)));
        }

        return expiries;
    }

    // lamma el mowazzaf yitlaa: kol saa ma khilsat qabl akhir yom, hatta saat el usbu el sadis elli lissa ma sarat tinsaraf
    public static decimal Owed(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account)
    {
        var lastDay = user.LastDay!.Value;

        // el shahr byinkasab bi akhir yom fih, fa el ledger la akhir shahr el mowazzaf
        var monthEnd = new DateTime(lastDay.Year, lastDay.Month, DateTime.DaysInMonth(lastDay.Year, lastDay.Month));
        var lines = Ledger(user, schedules, settings, daysOff, requests, account, monthEnd);

        return Math.Round(lines.Where(l => l.Expires >= lastDay && l.Kind != Expired).Sum(l => l.Hours), 2);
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
            .Where(r => r.Kind == Holiday && r.Account == account && (r.Status == Waiting || r.Status == Approved))
            .SelectMany(r => Days(r.FirstDay!.Value, r.LastDay!.Value))
            .Distinct()
            .ToList();
    }

    public static void CheckRequest(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime firstDay, DateTime lastDay)
    {
        if (lastDay < firstDay) throw new ValidationException("The last day is before the first day");

        if (RequestHours(schedules, daysOff, firstDay, lastDay) == 0) throw new ValidationException("There are no working days in these dates");

        // el ghalat bil talab nafso 400, w elli byitdarab maa el mahfuz 409
        // nafs el yom ma bintalab marten, hatta min el hsab el tani
        var booked = HolidayDays(requests, Weeks1To5).Concat(HolidayDays(requests, Week6));
        if (booked.Any(d => d >= firstDay && d <= lastDay)) throw new InvalidOperationException("Some of these days are already asked for");

        var withNew = WithNew(requests, account, firstDay, lastDay);

        // ferie 1-5 btinzal la -1 usbu bas, wel usbu el sadis ma binzal taht el 0
        var lowest = account == Weeks1To5 ? -WeeklyHours(ScheduleOn(schedules, lastDay)!) : 0;

        // bnfhas kol yom min hon w jay, ashan el talabat elli baadu kaman
        foreach (var day in HolidayDays(withNew, account).Where(d => d >= firstDay))
        {
            if (Balance(user, schedules, settings, daysOff, withNew, account, day) < lowest)
                throw new InvalidOperationException("Not enough hours");
        }

        // fi 31 August lazem el saldo ykun 0 aw aktar
        if (account == Weeks1To5)
        {
            var august31 = new DateTime(lastDay.Month <= 8 ? lastDay.Year : lastDay.Year + 1, 8, 31);
            if (Balance(user, schedules, settings, daysOff, withNew, account, august31) < 0)
                throw new InvalidOperationException("The balance can't be below 0 on 31 August");
        }
    }

    // tahzirat lal muhasib bas, hu biqarrer
    public static List<string> Warnings(User user, List<Schedule> schedules, List<Setting> settings, List<DateTime> daysOff, List<HolidayRequest> requests, string account, DateTime firstDay, DateTime lastDay, DateTime askedOn)
    {
        var warnings = new List<string>();

        // el usbu el sadis el mowazzaf biqarrer imta yakhdo, fa ma elo tahzirat
        if (account != Weeks1To5) return warnings;

        // ijazat el seif (May la September) bidha 3 shuhur, el baqi shahr
        var summer = firstDay.Month >= 5 && firstDay.Month <= 9;
        var noticeMonths = SettingOn(settings, summer ? "notice_main_months" : "notice_other_months", firstDay);
        if (firstDay < askedOn.AddMonths((int)noticeMonths)) warnings.Add("Short notice");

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
        var newRequest = new HolidayRequest { Kind = Holiday, Account = account, FirstDay = firstDay, LastDay = lastDay, Status = Waiting };
        return requests.Append(newRequest).ToList();
    }

    // el ijaza elli bdat ma btitqata, fa bas el maqbula elli lissa ma bdat
    public static void CheckCancel(HolidayRequest holiday, DateTime today)
    {
        if (holiday.Kind != Holiday || holiday.Status != Approved) throw new InvalidOperationException("Only approved holiday can be cancelled");

        if (holiday.FirstDay <= today) throw new InvalidOperationException("This holiday has already started");
    }

    // naql usbu wahad bas min ferie 1-5, w el system owner byiftaho aw bisakkro
    public static void CheckTransfer(List<Schedule> schedules, List<Setting> settings, List<HolidayRequest> requests, decimal hours, DateTime today)
    {
        if (SettingOn(settings, "transfer_enabled", today) == 0) throw new InvalidOperationException("Transfer is not allowed");

        // elli lissa ma bada shughl ma elo schedule el yom, fa ma fi usbu nqisu fih
        var schedule = ScheduleOn(schedules, today) ?? throw new InvalidOperationException("You haven't started yet");
        if (hours <= 0 || hours > WeeklyHours(schedule)) throw new ValidationException("You can transfer at most 1 week");

        // naql wahad bas min kol fatra, ashan ma yisir aktar min usbu
        var from = TransferFrom(today);
        if (requests.Any(r => r.Kind == Transfer && (r.Status == Waiting || r.Status == Approved) && TransferFrom(r.AskedAt.Date) == from))
            throw new InvalidOperationException("You already asked to transfer from this period");
    }

    // el naql byiji min el fatra elli btikhlas awwal
    public static Period TransferFrom(DateTime askedOn)
    {
        return UsableOn(Weeks1To5, askedOn).First();
    }

    // tul el yom = saat el usbu / ayyam el shughl (37 / 5 = 7.4)
    public static decimal DayLength(Schedule schedule)
    {
        var workDays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        return WeeklyHours(schedule) / workDays.Count(day => HoursOn(schedule, day) > 0);
    }
}

public record Period(DateTime EarnFrom, DateTime EarnTo, DateTime UseFrom, DateTime UseTo);

public record LedgerLine(DateTime Date, string Kind, decimal Hours, DateTime Expires);

public record Expiry(DateTime Date, decimal HoursLeft);
