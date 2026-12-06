using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace Api;

[ApiController]
[Route("[controller]")]
public class BalancesController(HolidayService service) : ControllerBase
{
    // el mowazzaf bishuf saldo nafso bas
    [Authorize(Roles = Roles.Employee)]
    [HttpGet(nameof(GetMine))]
    public async Task<List<BalanceResponse>> GetMine([FromQuery] DateTime? date)
    {
        return await service.GetMyBalances(UserId, date);
    }

    // el muhasib bishuf kol el mowazzafin
    [Authorize(Roles = Roles.Accountant)]
    [HttpGet(nameof(GetAll))]
    public async Task<List<EmployeeBalancesResponse>> GetAll()
    {
        return await service.GetAllBalances();
    }

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
