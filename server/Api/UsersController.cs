using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace Api;

[ApiController]
[Route("[controller]")]
public class UsersController(UserService service) : ControllerBase
{
    // bas el system owner bizid users
    [Authorize(Roles = Roles.Owner)]
    [HttpPost(nameof(Create))]
    public async Task<UserResponse> Create([FromBody] CreateUserRequest request)
    {
        return await service.Create(request, UserId);
    }

    [Authorize(Roles = $"{Roles.Owner},{Roles.Accountant}")]
    [HttpGet(nameof(GetAll))]
    public async Task<List<UserResponse>> GetAll()
    {
        return await service.GetAll();
    }

    [Authorize(Roles = Roles.Owner)]
    [HttpPatch(nameof(SetLastDay))]
    public async Task<UserResponse> SetLastDay([FromBody] SetLastDayRequest request)
    {
        return await service.SetLastDay(request);
    }

    // el muhasib wel system owner bighayyru el schedule, el mowazzaf la
    [Authorize(Roles = $"{Roles.Owner},{Roles.Accountant}")]
    [HttpPost(nameof(AddSchedule))]
    public async Task<ScheduleResponse> AddSchedule([FromBody] AddScheduleRequest request)
    {
        return await service.AddSchedule(request, UserId);
    }

    [Authorize(Roles = $"{Roles.Owner},{Roles.Accountant}")]
    [HttpGet(nameof(GetSchedules))]
    public async Task<List<ScheduleResponse>> GetSchedules([FromQuery] Guid userId)
    {
        return await service.GetSchedules(userId);
    }

    // meen zad: el id min el token, mish min el talab
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
