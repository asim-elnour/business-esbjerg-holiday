using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace Api;

[ApiController]
[Route("[controller]")]
public class RequestsController(HolidayService service) : ControllerBase
{
    // el mowazzaf bitlub la nafso bas: el id min el token, mish min el talab
    [Authorize(Roles = Roles.Employee)]
    [HttpPost(nameof(Ask))]
    public async Task<RequestResponse> Ask([FromBody] AskRequest request)
    {
        return await service.Ask(UserId, request);
    }

    [Authorize(Roles = Roles.Employee)]
    [HttpPost(nameof(AskCancel))]
    public async Task<RequestResponse> AskCancel([FromQuery] Guid holidayId)
    {
        return await service.AskCancel(UserId, holidayId);
    }

    [Authorize(Roles = Roles.Employee)]
    [HttpPost(nameof(AskTransfer))]
    public async Task<RequestResponse> AskTransfer([FromQuery] decimal hours)
    {
        return await service.AskTransfer(UserId, hours);
    }

    [Authorize(Roles = Roles.Employee)]
    [HttpGet(nameof(GetMine))]
    public async Task<List<RequestResponse>> GetMine()
    {
        return await service.GetMine(UserId);
    }

    // el muhasib bas biqarrer
    [Authorize(Roles = Roles.Accountant)]
    [HttpGet(nameof(GetWaiting))]
    public async Task<List<WaitingResponse>> GetWaiting()
    {
        return await service.GetWaiting();
    }

    [Authorize(Roles = Roles.Accountant)]
    [HttpPatch(nameof(Approve))]
    public async Task<RequestResponse> Approve([FromQuery] Guid requestId)
    {
        return await service.Approve(requestId);
    }

    [Authorize(Roles = Roles.Accountant)]
    [HttpPatch(nameof(Decline))]
    public async Task<RequestResponse> Decline([FromQuery] Guid requestId)
    {
        return await service.Decline(requestId);
    }

    // kol wahad bishuf meen ghayib w imta
    [HttpGet(nameof(GetCalendar))]
    public async Task<List<CalendarRow>> GetCalendar([FromQuery] int year, [FromQuery] int month)
    {
        return await service.GetCalendar(year, month);
    }

    // el token fahaso JwtBearer aslan, fa el id fih sahih
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
