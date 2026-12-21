using ERP_API.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ERP_API.Controllers
{
    [Route("api/denimfabric")]
    [ApiController]
    public class DenimFabricController : ControllerBase
    {
        private readonly IDenimFabricService _service;

        public DenimFabricController(IDenimFabricService service)
        {
            _service = service;
        }

        [HttpGet]
        [Route("getsummary")]
        public async Task<IActionResult> GetSummary()
        {
            var data = await _service.GetSummary();

            if (data == null)
            {
                return NotFound(new { error = "No Data Found" });
            }

            return Ok(data);
        }

        [HttpGet("getmarketingteamstatus")]
        public async Task<IActionResult> GetMarketingTeamStatus()
        {
            return Ok(await _service.GetMarketingTeamStatus());
        }

        [HttpGet("getlastsevendaysdelivery")]
        public async Task<IActionResult> GetLastSevenDaysDelivery()
        {
            return Ok(await _service.GetLastSevenDaysDelivery());
        }
    }
}
