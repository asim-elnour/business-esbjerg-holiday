using System.ComponentModel.DataAnnotations;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;

namespace Service;

public class HolidayService(HolidayDb db, IDateTimeProvider clock)
{
    // bnitlub w bnshuf la sanatain bas, ashan el ledger ma yimshi sinin bala faide
    public const int MaxYearsAhead = 2;

    public async Task<RequestResponse> Ask(Guid userId, AskRequest request)
    {
        // 1) el talab nafso
        if (request.Account != HolidayRules.Weeks1To5 && request.Account != HolidayRules.Week6)
            throw new ValidationException($"Account must be {HolidayRules.Weeks1To5} or {HolidayRules.Week6}");
        if (request.FirstDay == null || request.LastDay == null) throw new ValidationException("First and last day are required");
        var firstDay = request.FirstDay.Value.Date;
        var lastDay = request.LastDay.Value.Date;
        var today = clock.Now.Date;
        // el muhasib lazem yilhaq yqarrer qabl ma tibda, w el madi ma bnghayyro
        if (firstDay <= today) throw new ValidationException("Holiday can start tomorrow at the earliest");
        if (lastDay > today.AddYears(MaxYearsAhead)) throw new ValidationException($"You can ask at most {MaxYearsAhead} years ahead");

        // 2) el qawanin maa el data el mahfuza
        var data = await Load(userId);
        if (firstDay < data.User.FirstDay || lastDay > data.User.LastDay)
            throw new InvalidOperationException("You don't work here on all of these days");
        HolidayRules.CheckRequest(data.User, data.Schedules, data.Settings, data.DaysOff, data.Requests, request.Account, firstDay, lastDay);

        // 3) byistanna el muhasib, w min hala bihjiz el saat
        var holiday = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Kind = HolidayRules.Holiday,
            Account = request.Account,
            FirstDay = firstDay,
            LastDay = lastDay,
            Status = HolidayRules.Waiting,
            AskedAt = clock.Now.ToUniversalTime()
        };
        await db.InsertAsync(holiday);
        return RequestResponse.From(holiday);
    }

    // ijaza maqbula ma btinlagha illa bi talab lal muhasib
    public async Task<RequestResponse> AskCancel(Guid userId, Guid holidayId)
    {
        // bas ijaztak inta: ijazat el ghair ka innha mish mawjude
        var holiday = await db.HolidayRequests.FirstOrDefaultAsync(r => r.Id == holidayId && r.UserId == userId)
                      ?? throw new KeyNotFoundException("Holiday not found");
        HolidayRules.CheckCancel(holiday, clock.Now.Date);
        if (await db.HolidayRequests.AnyAsync(r => r.CancelsId == holiday.Id && r.Status == HolidayRules.Waiting))
            throw new InvalidOperationException("You already asked to cancel this holiday");

        // byakhod tawarikh el ijaza, ashan el muhasib yshufha
        var cancel = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Kind = HolidayRules.Cancel,
            Account = holiday.Account,
            FirstDay = holiday.FirstDay,
            LastDay = holiday.LastDay,
            CancelsId = holiday.Id,
            Status = HolidayRules.Waiting,
            AskedAt = clock.Now.ToUniversalTime()
        };
        await db.InsertAsync(cancel);
        return RequestResponse.From(cancel);
    }

    // naql saat ferie 1-5 lal fatra el jaye, iza el system owner fatah el naql
    public async Task<RequestResponse> AskTransfer(Guid userId, decimal hours)
    {
        var data = await Load(userId);
        HolidayRules.CheckTransfer(data.Schedules, data.Settings, data.Requests, hours, clock.Now.Date);

        var transfer = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Kind = HolidayRules.Transfer,
            Account = HolidayRules.Weeks1To5,
            Hours = hours,
            Status = HolidayRules.Waiting,
            AskedAt = clock.Now.ToUniversalTime()
        };
        await db.InsertAsync(transfer);
        return RequestResponse.From(transfer);
    }

    public async Task<List<RequestResponse>> GetMine(Guid userId)
    {
        return await db.HolidayRequests.Where(r => r.UserId == userId).OrderByDescending(r => r.AskedAt).Select(r => RequestResponse.From(r)).ToListAsync();
    }

    // el muhasib bishuf kol talab mustanni, maa esm el mowazzaf w el tahzirat
    public async Task<List<WaitingResponse>> GetWaiting()
    {
        var waiting = await db.HolidayRequests.Where(r => r.Status == HolidayRules.Waiting).OrderBy(r => r.AskedAt).ToListAsync();

        var result = new List<WaitingResponse>();
        foreach (var request in waiting)
        {
            var data = await Load(request.UserId);

            // el tahzirat bas lal ijaza, mish lal ilgha wala lal naql
            var warnings = request.Kind == HolidayRules.Holiday
                ? HolidayRules.Warnings(data.User, data.Schedules, data.Settings, data.DaysOff, data.Requests, request.Account, request.FirstDay!.Value, request.LastDay!.Value, request.AskedAt.Date)
                : new List<string>();
            result.Add(new WaitingResponse(data.User.Name, RequestResponse.From(request), warnings));
        }

        return result;
    }

    public async Task<RequestResponse> Approve(Guid requestId)
    {
        // 1) bas el talab el mustanni
        var request = await FindWaiting(requestId);
        var today = clock.Now.Date;

        // 2) el ilgha bas qabl ma tibda el ijaza, w el naql bas qabl ma tikhlas fatarto
        HolidayRequest? holiday = null;
        if (request.Kind == HolidayRules.Cancel)
        {
            holiday = await db.HolidayRequests.FindAsync(request.CancelsId!.Value) ?? throw new KeyNotFoundException("Holiday not found");
            HolidayRules.CheckCancel(holiday, today);
        }
        // fatra khilsat: el saat ruhat aw indafaat, w ma bnghayyer el madi
        if (request.Kind == HolidayRules.Transfer && HolidayRules.TransferFrom(request.AskedAt.Date).UseTo < today)
            throw new InvalidOperationException("The period of this transfer has already ended");

        // 3) el talab wel ijaza elli btitlagha sawa, aw wala wahad
        request.Status = HolidayRules.Approved;
        request.DecidedAt = clock.Now.ToUniversalTime();
        using var transaction = await db.BeginTransactionAsync();
        await db.UpdateAsync(request);
        if (holiday != null)
        {
            holiday.Status = HolidayRules.Cancelled;
            await db.UpdateAsync(holiday);
        }
        await transaction.CommitAsync();

        return RequestResponse.From(request);
    }

    // el marfud ma bihsab, fa el ayyam btirja fadye w el saat btirja lal saldo
    public async Task<RequestResponse> Decline(Guid requestId)
    {
        var request = await FindWaiting(requestId);
        request.Status = HolidayRules.Declined;
        request.DecidedAt = clock.Now.ToUniversalTime();
        await db.UpdateAsync(request);
        return RequestResponse.From(request);
    }

    // shahr wahad: kol mowazzaf w ayyam ijazto el maqbula, w el client bihsib kam wahad ghayib kol yom
    public async Task<List<CalendarRow>> GetCalendar(int year, int month)
    {
        // el data btibda 2000, w ghair heik DateTime byirmi ghalat 500
        if (year < 2000 || year > 2100 || month < 1 || month > 12) throw new ValidationException("No such month");
        var first = new DateTime(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        // el yom el mamsuh rijaa yom shughl
        var daysOff = await db.DaysOffs.Where(d => d.DeletedAt == null).Select(d => d.Day).ToListAsync();

        // bas elli kanu bishtghlu bi hadha el shahr
        var employees = await db.Users
            .Where(u => u.Role == Roles.Employee && u.FirstDay <= last && (u.LastDay == null || u.LastDay >= first))
            .OrderBy(u => u.Name)
            .ToListAsync();

        var rows = new List<CalendarRow>();
        foreach (var user in employees)
        {
            var schedules = await db.Schedules.Where(s => s.UserId == user.Id).ToListAsync();
            var holidays = await db.HolidayRequests
                .Where(r => r.UserId == user.Id && r.Kind == HolidayRules.Holiday && r.Status == HolidayRules.Approved)
                .ToListAsync();

            // ayyam el shughl bas: el weekend wel ijazat el rasmiya mish ghiyab
            var days = holidays
                .SelectMany(h => HolidayRules.Days(h.FirstDay!.Value, h.LastDay!.Value))
                .Where(day => day >= first && day <= last && HolidayRules.DayCost(schedules, daysOff, day) > 0)
                .OrderBy(day => day)
                .ToList();
            rows.Add(new CalendarRow(user.Id, user.Name, days));
        }

        return rows;
    }

    // el saldo el yom, w bi tarikh biikhtaro el mowazzaf: "qaddeish bqdar akhod iza stanneit la December?"
    public async Task<List<BalanceResponse>> GetMyBalances(Guid userId, DateTime? date)
    {
        var today = clock.Now.Date;
        var onDate = date?.Date ?? today;
        if (onDate < today || onDate > today.AddYears(MaxYearsAhead))
            throw new ValidationException($"Pick a date from today and at most {MaxYearsAhead} years ahead");

        var data = await Load(userId);
        return new List<BalanceResponse>
        {
            Balance(data, HolidayRules.Weeks1To5, today, onDate),
            Balance(data, HolidayRules.Week6, today, onDate)
        };
    }

    // el muhasib bishuf kol el mowazzafin, qiraa bas
    public async Task<List<EmployeeBalancesResponse>> GetAllBalances()
    {
        var today = clock.Now.Date;
        var employees = await db.Users.Where(u => u.Role == Roles.Employee).OrderBy(u => u.Name).ToListAsync();

        var result = new List<EmployeeBalancesResponse>();
        foreach (var user in employees)
        {
            var data = await Load(user.Id);
            var accounts = new List<BalanceResponse>
            {
                Balance(data, HolidayRules.Weeks1To5, today, today),
                Balance(data, HolidayRules.Week6, today, today)
            };
            result.Add(new EmployeeBalancesResponse(user.Id, user.Name, user.LastDay, accounts));
        }

        return result;
    }

    // el muhasib biqarrer marra wahde bas
    private async Task<HolidayRequest> FindWaiting(Guid requestId)
    {
        var request = await db.HolidayRequests.FindAsync(requestId) ?? throw new KeyNotFoundException("Request not found");
        if (request.Status != HolidayRules.Waiting) throw new InvalidOperationException("This request is already decided");
        return request;
    }

    private static BalanceResponse Balance(EmployeeData data, string account, DateTime today, DateTime onDate)
    {
        var (user, schedules, settings, daysOff, requests) = data;

        // Owed bas lal mowazzaf elli elo akhir yom
        return new BalanceResponse(
            account,
            HolidayRules.Balance(user, schedules, settings, daysOff, requests, account, today),
            HolidayRules.Balance(user, schedules, settings, daysOff, requests, account, onDate),
            user.LastDay == null ? null : HolidayRules.Owed(user, schedules, settings, daysOff, requests, account),
            HolidayRules.Expiries(user, schedules, settings, daysOff, requests, account, today));
    }

    // kol el data elli el qawanin bidha la mowazzaf wahad
    private async Task<EmployeeData> Load(Guid userId)
    {
        var user = await db.Users.FindAsync(userId) ?? throw new KeyNotFoundException("User not found");
        var schedules = await db.Schedules.Where(s => s.UserId == userId).ToListAsync();
        // el mamsuh byidall lal history bas, ma byinhasab
        var settings = await db.Settings.Where(s => s.DeletedAt == null).ToListAsync();
        var daysOff = await db.DaysOffs.Where(d => d.DeletedAt == null).Select(d => d.Day).ToListAsync();
        var requests = await db.HolidayRequests.Where(r => r.UserId == userId).ToListAsync();
        return new EmployeeData(user, schedules, settings, daysOff, requests);
    }

    // el khams lists sawa, ashan ma nibaathhom wahad wahad kol marra
    private record EmployeeData(User User, List<Schedule> Schedules, List<Setting> Settings, List<DateTime> DaysOff, List<HolidayRequest> Requests);
}

public record AskRequest(string Account, DateTime? FirstDay, DateTime? LastDay);

public record RequestResponse(Guid Id, string Kind, string Account, DateTime? FirstDay, DateTime? LastDay, Guid? CancelsId, decimal? Hours, string Status, DateTimeOffset AskedAt, DateTimeOffset? DecidedAt)
{
    public static RequestResponse From(HolidayRequest r) =>
        new(r.Id, r.Kind, r.Account, r.FirstDay, r.LastDay, r.CancelsId, r.Hours, r.Status, r.AskedAt, r.DecidedAt);
}

public record WaitingResponse(string Name, RequestResponse Request, List<string> Warnings);

// saff wahad bil calendar: el mowazzaf w ayyam ghiyabo bil shahr
public record CalendarRow(Guid UserId, string Name, List<DateTime> Days);

// Today w OnDate: el saat elli mumkin tinsaraf. Owed: el saat elli bitindafa lamma yitlaa
public record BalanceResponse(string Account, decimal Today, decimal OnDate, decimal? Owed, List<Expiry> Expiries);

public record EmployeeBalancesResponse(Guid UserId, string Name, DateTime? LastDay, List<BalanceResponse> Accounts);
