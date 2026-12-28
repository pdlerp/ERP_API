using ERP_API.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ERP_API.Controllers
{
    [Route("api/hrm")]
    [ApiController]
    public class HRMController : ControllerBase
    {
        private readonly IHRMService _service;

        public HRMController(IHRMService service)
        {
            _service = service;
        }

        [HttpGet("getSalarySummary")]
        public async Task<IActionResult> GetSalarySummary()
        {
            var data = await _service.GetSalarySummary();
            return data == null ? NotFound(new { error = "No Data Found" }) : Ok(data);
        }

        [HttpGet("getPayrollComposition")]
        public async Task<IActionResult> GetPayrollComposition()
        {
            return Ok(await _service.GetPayrollComposition());
        }

        [HttpGet("getPayrollTrend")]
        public async Task<IActionResult> GetPayrollTrend()
        {
            return Ok(await _service.GetPayrollTrend());
        }

        [HttpGet("getUnitWiseSalarySummary")]
        public async Task<IActionResult> GetUnitWiseSalarySummary()
        {
            return Ok(await _service.GetUnitWiseSalarySummary());
        }
    }
}
