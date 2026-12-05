using System.ComponentModel.DataAnnotations;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;

namespace Service;

public class UserService(HolidayDb db, IPasswordHasher hasher, IDateTimeProvider clock)
{
    // kol el accounts emailat Business Esbjerg
    public const string EmailDomain = "@businessesbjerg.com";
    public const int MinPasswordLength = 8;

    public async Task<UserResponse> Create(CreateUserRequest request)
    {
        // 1) el talab nafso
        var email = request.Email.Trim().ToLower();
        if (!email.EndsWith(EmailDomain) || email.Length == EmailDomain.Length)
            throw new ValidationException($"The email must end with {EmailDomain}");
        var name = request.Name.Trim();
        if (name.Length == 0) throw new ValidationException("Name is required");
        if (request.Password.Length < MinPasswordLength)
            throw new ValidationException($"The password must be at least {MinPasswordLength} characters");
        // el system owner bas min el secrets
        if (request.Role != Roles.Employee && request.Role != Roles.Accountant)
            throw new ValidationException("Role must be employee or accountant");
        if (request.FirstDay == null) throw new ValidationException("First day is required");
        // login el muhasib mish mowazzaf, fa ma elo schedule
        if (request.Role == Roles.Employee) CheckWeek(request.Week);
        else if (request.Week != null) throw new ValidationException("Only an employee has a work schedule");

        // 2) elli byitdarab maa el mahfuz
        if (await db.Users.AnyAsync(u => u.Email == email))
            throw new InvalidOperationException("That email is already used");
        if (request.Role == Roles.Accountant && await db.Users.AnyAsync(u => u.Role == Roles.Accountant))
            throw new InvalidOperationException("There is already an accountant");

        // 3) el server bihutt el id w bihash el password
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            Name = name,
            PasswordHash = hasher.HashAndSaltPassword(request.Password),
            Role = request.Role,
            FirstDay = request.FirstDay.Value.Date
        };

        // el user w awwal schedule sawa, aw wala wahad
        using var transaction = await db.BeginTransactionAsync();
        await db.InsertAsync(user);
        if (request.Week != null) await db.InsertAsync(NewSchedule(user.Id, MondayOf(user.FirstDay), request.Week));
        await transaction.CommitAsync();

        return UserResponse.From(user);
    }

    public async Task<List<UserResponse>> GetAll()
    {
        return await db.Users.OrderBy(u => u.Name).Select(u => UserResponse.From(u)).ToListAsync();
    }

    // el mowazzaf elli taarak: ma byiksab shi baad akhir yom
    public async Task<UserResponse> SetLastDay(SetLastDayRequest request)
    {
        if (request.LastDay == null) throw new ValidationException("Last day is required");
        var lastDay = request.LastDay.Value.Date;
        if (lastDay < clock.Now.Date) throw new ValidationException("The last day can't be in the past");

        var user = await db.Users.FindAsync(request.UserId) ?? throw new KeyNotFoundException("User not found");
        if (user.Role != Roles.Employee) throw new InvalidOperationException("Only an employee has a last day");
        if (lastDay < user.FirstDay) throw new InvalidOperationException("The last day is before the first day");

        user.LastDay = lastDay;
        await db.UpdateAsync(user);
        return UserResponse.From(user);
    }

    // schedule jdid min yom ithnein, w el qadim byidall ashan el history
    public async Task<ScheduleResponse> AddSchedule(AddScheduleRequest request)
    {
        if (request.ValidFrom == null) throw new ValidationException("Valid from is required");
        var validFrom = request.ValidFrom.Value.Date;
        if (validFrom.DayOfWeek != DayOfWeek.Monday) throw new ValidationException("A schedule starts on a Monday");
        // ma bnghayyer el madi: el saat elli ansarafat aw ankasabat btidall nafsha
        if (validFrom < clock.Now.Date) throw new ValidationException("A new schedule can't start in the past");
        CheckWeek(request.Week);

        var user = await db.Users.FindAsync(request.UserId) ?? throw new KeyNotFoundException("User not found");
        if (user.Role != Roles.Employee) throw new InvalidOperationException("Only an employee has a work schedule");
        if (await db.Schedules.AnyAsync(s => s.UserId == user.Id && s.ValidFrom == validFrom))
            throw new InvalidOperationException("There is already a schedule from that Monday");

        var schedule = NewSchedule(user.Id, validFrom, request.Week);
        await db.InsertAsync(schedule);
        return ScheduleResponse.From(schedule);
    }

    public async Task<List<ScheduleResponse>> GetSchedules(Guid userId)
    {
        _ = await db.Users.FindAsync(userId) ?? throw new KeyNotFoundException("User not found");
        return await db.Schedules.Where(s => s.UserId == userId).OrderBy(s => s.ValidFrom).Select(s => ScheduleResponse.From(s)).ToListAsync();
    }

    // kol yom: ya el tnein fadyin (ma fi shughl), ya el tnein maktubin w el bidaya qabl el nihaya
    private static void CheckWeek(WorkWeek? week)
    {
        if (week == null) throw new ValidationException("An employee needs a work schedule");

        var days = new (TimeSpan? From, TimeSpan? To)[]
        {
            (week.MondayFrom, week.MondayTo), (week.TuesdayFrom, week.TuesdayTo), (week.WednesdayFrom, week.WednesdayTo),
            (week.ThursdayFrom, week.ThursdayTo), (week.FridayFrom, week.FridayTo)
        };
        foreach (var day in days)
        {
            if ((day.From == null) != (day.To == null)) throw new ValidationException("Each day needs both From and To, or neither");
            if (day.From < TimeSpan.Zero || day.To > TimeSpan.FromHours(24)) throw new ValidationException("Times must be inside the day");
            if (day.From >= day.To) throw new ValidationException("From must be before To");
        }
        if (days.All(day => day.From == null)) throw new ValidationException("The schedule needs at least one working day");
    }

    // el ithnein min nafs el usbu: Sunday 0, Monday 1 ... fa (yom + 6) % 7 = ayyam min el ithnein
    private static DateTime MondayOf(DateTime day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    private static Schedule NewSchedule(Guid userId, DateTime validFrom, WorkWeek week) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        ValidFrom = validFrom,
        MondayFrom = week.MondayFrom, MondayTo = week.MondayTo,
        TuesdayFrom = week.TuesdayFrom, TuesdayTo = week.TuesdayTo,
        WednesdayFrom = week.WednesdayFrom, WednesdayTo = week.WednesdayTo,
        ThursdayFrom = week.ThursdayFrom, ThursdayTo = week.ThursdayTo,
        FridayFrom = week.FridayFrom, FridayTo = week.FridayTo
    };
}

public record CreateUserRequest(string Email, string Name, string Password, string Role, DateTime? FirstDay, WorkWeek? Week);

public record SetLastDayRequest(Guid UserId, DateTime? LastDay);

public record AddScheduleRequest(Guid UserId, DateTime? ValidFrom, WorkWeek Week);

// el saat "HH:mm:ss", w yom bala shughl el tnein fadyin
public record WorkWeek(
    TimeSpan? MondayFrom, TimeSpan? MondayTo,
    TimeSpan? TuesdayFrom, TimeSpan? TuesdayTo,
    TimeSpan? WednesdayFrom, TimeSpan? WednesdayTo,
    TimeSpan? ThursdayFrom, TimeSpan? ThursdayTo,
    TimeSpan? FridayFrom, TimeSpan? FridayTo);

public record ScheduleResponse(Guid Id, Guid UserId, DateTime ValidFrom, WorkWeek Week)
{
    public static ScheduleResponse From(Schedule s) => new(s.Id, s.UserId, s.ValidFrom, new WorkWeek(
        s.MondayFrom, s.MondayTo, s.TuesdayFrom, s.TuesdayTo, s.WednesdayFrom, s.WednesdayTo,
        s.ThursdayFrom, s.ThursdayTo, s.FridayFrom, s.FridayTo));
}
