using ERP_API.Interfaces;
using ERP_API.Services;
using Microsoft.AspNetCore.Mvc;

namespace ERP_API.Controllers
{
    [Route("api/hrm")]
    [ApiController]
    [ServiceFilter(typeof(HRMAccess))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class HRMController : ControllerBase
    {
        private readonly IHRMService _service;

        public HRMController(IHRMService service)
        {
            _service = service;
        }

        [HttpGet("getSalarySummary")]
        public async Task<IActionResult> GetSalarySummary(DateTime? period = null)
        {
            var data = await _service.GetSalarySummary(period);
            return data == null ? NotFound(new { error = "No Data Found" }) : Ok(data);
        }

        [HttpGet("getPayrollComposition")]
        public async Task<IActionResult> GetPayrollComposition(DateTime? period = null)
        {
            return Ok(await _service.GetPayrollComposition(period));
        }

        [HttpGet("getPayrollTrend")]
        public async Task<IActionResult> GetPayrollTrend(DateTime? period = null, int? companyId = null)
        {
            return Ok(await _service.GetPayrollTrend(period, companyId));
        }

        [HttpGet("getUnitWiseSalarySummary")]
        public async Task<IActionResult> GetUnitWiseSalarySummary(DateTime? period = null)
        {
            return Ok(await _service.GetUnitWiseSalarySummary(period));
        }
    }
}
