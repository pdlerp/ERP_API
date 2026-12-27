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

        [HttpGet("getUnitWiseSalarySummary")]
        public async Task<IActionResult> GetUnitWiseSalarySummary()
        {
            return Ok(await _service.GetUnitWiseSalarySummary());
        }
    }
}
