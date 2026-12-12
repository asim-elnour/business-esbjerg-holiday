using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace Api;

[ApiController]
[Route("[controller]")]
public class SettingsController(SettingsService service) : ControllerBase
{
    // el qawanin el amme lal system owner bas
    [Authorize(Roles = Roles.Owner)]
    [HttpPost(nameof(AddSetting))]
    public async Task<SettingResponse> AddSetting([FromBody] AddSettingRequest request)
    {
        return await service.AddSetting(request);
    }

    [Authorize(Roles = Roles.Owner)]
    [HttpGet(nameof(GetSettings))]
    public async Task<List<SettingResponse>> GetSettings()
    {
        return await service.GetSettings();
    }

    [Authorize(Roles = Roles.Owner)]
    [HttpDelete(nameof(DeleteSetting))]
    public async Task DeleteSetting([FromQuery] Guid settingId)
    {
        await service.DeleteSetting(settingId, UserId);
    }

    [Authorize(Roles = Roles.Owner)]
    [HttpPost(nameof(AddDayOff))]
    public async Task<DayOffResponse> AddDayOff([FromBody] AddDayOffRequest request)
    {
        return await service.AddDayOff(request);
    }

    [Authorize(Roles = Roles.Owner)]
    [HttpDelete(nameof(DeleteDayOff))]
    public async Task DeleteDayOff([FromQuery] Guid dayOffId)
    {
        await service.DeleteDayOff(dayOffId, UserId);
    }

    // kol wahad bishuf el ijazat el rasmiya bil calendar
    [HttpGet(nameof(GetDaysOff))]
    public async Task<List<DayOffResponse>> GetDaysOff()
    {
        return await service.GetDaysOff();
    }

    // meen masah: el id min el token, mish min el talab
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
