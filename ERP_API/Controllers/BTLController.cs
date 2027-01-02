using ERP_API.Interfaces;
using ERP_API.Services;
using Microsoft.AspNetCore.Mvc;

namespace ERP_API.Controllers;

[Route("api/btl")]
[ApiController]
[ServiceFilter(typeof(BTLAccess))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class BTLController : ControllerBase
{
    private readonly IBTLService _service;
    private readonly BTLAccess _access;

    public BTLController(IBTLService service, BTLAccess access)
    {
        _service = service;
        _access = access;
    }

    [HttpGet("getexportsummary")]
    public async Task<IActionResult> GetExportSummary(CancellationToken token, int reportTypeID = 1, int? yearID = null, int unitID = 0)
    {
        int currentYear = DateTime.UtcNow.AddHours(6).Year;
        int year = yearID ?? currentYear;
        if (reportTypeID is not (1 or 2) || unitID is not (0 or 101 or 102) || year < currentYear - 5 || year > currentYear)
            return BadRequest(new { error = "Select a valid report type, year and unit." });

        var data = await _service.GetExportSummary(_access.UserID, reportTypeID, year, unitID, token);
        return data == null ? StatusCode(StatusCodes.Status403Forbidden) : Ok(data);
    }
}
