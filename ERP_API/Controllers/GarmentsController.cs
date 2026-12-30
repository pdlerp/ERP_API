using ERP_API.Interfaces;
using ERP_API.Services;
using Microsoft.AspNetCore.Mvc;

namespace ERP_API.Controllers
{
    [Route("api/garments")]
    [ApiController]
    [ServiceFilter(typeof(GarmentsAccess))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class GarmentsController : ControllerBase
    {
        private readonly IGarmentsService _service;

        public GarmentsController(IGarmentsService service)
        {
            _service = service;
        }

        [HttpGet("getsummarycard")]
        public async Task<IActionResult> GetSummaryCard()
        {
            var data = await _service.GetSummaryCard();
            return data == null ? NotFound(new { error = "No Data Found" }) : Ok(data);
        }

        [HttpGet("gettoptenbrands")]
        public async Task<IActionResult> GetTopTenBrands()
        {
            return Ok(await _service.GetTopTenBrands());
        }

        [HttpGet("gettoptenstyles")]
        public async Task<IActionResult> GetTopTenStyles()
        {
            return Ok(await _service.GetTopTenStyles());
        }

        [HttpGet("getcurrentmonthorder")]
        public async Task<IActionResult> GetCurrentMonthOrder()
        {
            return Ok(await _service.GetCurrentMonthOrder());
        }

        [HttpGet("getsewproduction")]
        public async Task<IActionResult> GetSewProduction()
        {
            return Ok(await _service.GetSewProduction());
        }

        [HttpGet("getsewinghourlyproductionanddhu")]
        public async Task<IActionResult> GetSewingHourlyProductionAndDHU([FromQuery] DateTime? productionDate)
        {
            var date = productionDate?.Date ?? DateTime.UtcNow.AddHours(6).Date;
            return Ok(await _service.GetSewingHourlyProductionAndDHU(date));
        }
    }
}
