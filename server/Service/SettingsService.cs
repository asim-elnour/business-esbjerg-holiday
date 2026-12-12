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
        // el mamsuha ma btinhasab, fa tarikha byirjaa fadi
        if (await db.Settings.AnyAsync(s => s.Name == request.Name && s.ValidFrom == validFrom && s.DeletedAt == null))
            throw new InvalidOperationException("That setting already has a value from that date");

        var setting = new Setting { Id = Guid.NewGuid(), Name = request.Name, Value = request.Value, ValidFrom = validFrom };
        await db.InsertAsync(setting);
        return SettingResponse.From(setting);
    }

    // kol el qiyam, hatta el mamsuha maa meen masaha, ashan el history
    public async Task<List<SettingResponse>> GetSettings()
    {
        return await db.Settings
            .LoadWith(s => s.DeletedBy)
            .OrderBy(s => s.Name).ThenBy(s => s.ValidFrom)
            .Select(s => SettingResponse.From(s))
            .ToListAsync();
    }

    // bas qeema lissa ma bdat: el ayyam elli fatat hasabat bil qeema elli kanat
    public async Task DeleteSetting(Guid settingId, Guid deletedById)
    {
        var setting = await db.Settings.FirstOrDefaultAsync(s => s.Id == settingId)
                      ?? throw new KeyNotFoundException("No setting with that id");
        if (setting.DeletedAt != null) throw new InvalidOperationException("That value is already deleted");
        if (setting.ValidFrom <= clock.Now.Date)
            throw new InvalidOperationException("A value that has started can't be deleted");

        // ma bnimsah el row: bnkhazzen imta w meen, w el hsab byitjahalo
        setting.DeletedAt = clock.Now.ToUniversalTime();
        setting.DeletedById = deletedById;
        await db.UpdateAsync(setting);
    }

    // ijaza rasmiya aw yom min el sharike, bas min el yom w jay
    public async Task<DayOffResponse> AddDayOff(AddDayOffRequest request)
    {
        if (request.Day == null) throw new ValidationException("Day is required");
        var day = request.Day.Value.Date;
        if (day < clock.Now.Date) throw new ValidationException("A day off can't be in the past");
        var name = request.Name.Trim();
        if (name.Length == 0) throw new ValidationException("Name is required");

        // el yom el mamsuh byinfaa yinzad marra tanya
        if (await db.DaysOffs.AnyAsync(d => d.Day == day && d.DeletedAt == null))
            throw new InvalidOperationException("That day is already a day off");

        var dayOff = new DaysOff { Id = Guid.NewGuid(), Day = day, Name = name };
        await db.InsertAsync(dayOff);
        return DayOffResponse.From(dayOff);
    }

    // el ayyam elli fatat hasabat ijazat qadime, fa bas min el yom w jay
    public async Task DeleteDayOff(Guid dayOffId, Guid deletedById)
    {
        var dayOff = await db.DaysOffs.FirstOrDefaultAsync(d => d.Id == dayOffId)
                     ?? throw new KeyNotFoundException("No day off with that id");
        if (dayOff.DeletedAt != null) throw new InvalidOperationException("That day off is already deleted");
        if (dayOff.Day < clock.Now.Date)
            throw new InvalidOperationException("A day off that has passed can't be deleted");

        // nafs el shi: byidall bil list maa imta w meen
        dayOff.DeletedAt = clock.Now.ToUniversalTime();
        dayOff.DeletedById = deletedById;
        await db.UpdateAsync(dayOff);
    }

    // hatta el mamsuhin: el calendar byitjahalhom, w safhet Days off btwarjihom
    public async Task<List<DayOffResponse>> GetDaysOff()
    {
        return await db.DaysOffs
            .LoadWith(d => d.DeletedBy)
            .OrderBy(d => d.Day)
            .Select(d => DayOffResponse.From(d))
            .ToListAsync();
    }
}

public record AddSettingRequest(string Name, decimal Value, DateTime? ValidFrom);

// DeletedAt fadi = el qeema lissa shaghale
public record SettingResponse(Guid Id, string Name, decimal Value, DateTime ValidFrom, DateTimeOffset? DeletedAt, string? DeletedByName)
{
    public static SettingResponse From(Setting s) => new(s.Id, s.Name, s.Value, s.ValidFrom, s.DeletedAt, s.DeletedBy?.Name);
}

public record AddDayOffRequest(DateTime? Day, string Name);

public record DayOffResponse(Guid Id, DateTime Day, string Name, DateTimeOffset? DeletedAt, string? DeletedByName)
{
    public static DayOffResponse From(DaysOff d) => new(d.Id, d.Day, d.Name, d.DeletedAt, d.DeletedBy?.Name);
}
