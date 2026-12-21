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

        [HttpGet("gettop10brands")]
        public async Task<IActionResult> GetTop10Brands()
        {
            return Ok(await _service.GetTop10Brands());
        }

        [HttpGet("gettop10buyers")]
        public async Task<IActionResult> GetTop10Buyers()
        {
            return Ok(await _service.GetTop10Buyers());
        }

        [HttpGet("getproductionoverview")]
        public async Task<IActionResult> GetProductionOverview([FromQuery] DateTime? entryDate)
        {
            var date = entryDate?.Date ?? DateTime.UtcNow.AddHours(6).Date;
            var data = await _service.GetProductionOverview(date);
            return data == null ? NotFound(new { error = "No Data Found" }) : Ok(data);
        }

        [HttpGet("getproductiontrend")]
        public async Task<IActionResult> GetProductionTrend([FromQuery] DateTime? entryDate)
        {
            var date = entryDate?.Date ?? DateTime.UtcNow.AddHours(6).Date;
            return Ok(await _service.GetProductionTrend(date));
        }
    }
}
