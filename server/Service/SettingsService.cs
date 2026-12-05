using System.ComponentModel.DataAnnotations;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;

namespace Service;

public class SettingsService(HolidayDb db, IDateTimeProvider clock)
{
    // qeema jdida btibda min el yom aw baado, ashan el madi ma yitghayyar
    public async Task<SettingResponse> AddSetting(AddSettingRequest request)
    {
        if (request.ValidFrom == null) throw new ValidationException("Valid from is required");
        var validFrom = request.ValidFrom.Value.Date;
        if (validFrom < clock.Now.Date) throw new ValidationException("A new value can't start in the past");
        if (request.Value < 0) throw new ValidationException("The value can't be negative");

        // el asamy elli schema.sql zadha hiyye el masmuha, fa ma bniktibhom marra tanya hon
        if (!await db.Settings.AnyAsync(s => s.Name == request.Name))
            throw new KeyNotFoundException("No setting with that name");
        if (await db.Settings.AnyAsync(s => s.Name == request.Name && s.ValidFrom == validFrom))
            throw new InvalidOperationException("That setting already has a value from that date");

        var setting = new Setting { Id = Guid.NewGuid(), Name = request.Name, Value = request.Value, ValidFrom = validFrom };
        await db.InsertAsync(setting);
        return SettingResponse.From(setting);
    }

    public async Task<List<SettingResponse>> GetSettings()
    {
        return await db.Settings.OrderBy(s => s.Name).ThenBy(s => s.ValidFrom).Select(s => SettingResponse.From(s)).ToListAsync();
    }

    // ijaza rasmiya aw yom min el sharike, bas min el yom w jay
    public async Task<DayOffResponse> AddDayOff(AddDayOffRequest request)
    {
        if (request.Day == null) throw new ValidationException("Day is required");
        var day = request.Day.Value.Date;
        if (day < clock.Now.Date) throw new ValidationException("A day off can't be in the past");
        var name = request.Name.Trim();
        if (name.Length == 0) throw new ValidationException("Name is required");

        if (await db.DaysOffs.AnyAsync(d => d.Day == day))
            throw new InvalidOperationException("That day is already a day off");

        var dayOff = new DaysOff { Id = Guid.NewGuid(), Day = day, Name = name };
        await db.InsertAsync(dayOff);
        return DayOffResponse.From(dayOff);
    }

    public async Task<List<DayOffResponse>> GetDaysOff()
    {
        return await db.DaysOffs.OrderBy(d => d.Day).Select(d => DayOffResponse.From(d)).ToListAsync();
    }
}

public record AddSettingRequest(string Name, decimal Value, DateTime? ValidFrom);

public record SettingResponse(Guid Id, string Name, decimal Value, DateTime ValidFrom)
{
    public static SettingResponse From(Setting s) => new(s.Id, s.Name, s.Value, s.ValidFrom);
}

public record AddDayOffRequest(DateTime? Day, string Name);

public record DayOffResponse(Guid Id, DateTime Day, string Name)
{
    public static DayOffResponse From(DaysOff d) => new(d.Id, d.Day, d.Name);
}
