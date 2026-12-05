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
    [HttpPost(nameof(AddDayOff))]
    public async Task<DayOffResponse> AddDayOff([FromBody] AddDayOffRequest request)
    {
        return await service.AddDayOff(request);
    }

    // kol wahad bishuf el ijazat el rasmiya bil calendar
    [HttpGet(nameof(GetDaysOff))]
    public async Task<List<DayOffResponse>> GetDaysOff()
    {
        return await service.GetDaysOff();
    }
}
