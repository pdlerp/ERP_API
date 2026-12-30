using ERP_API.Models;

namespace ERP_API.Interfaces
{
    public interface IGarmentsService
    {
        Task<GarmentsSummary?> GetSummaryCard();
        Task<List<GarmentsRanking>> GetTopTenBrands();
        Task<List<GarmentsRanking>> GetTopTenStyles();
        Task<List<GarmentsOrder>> GetCurrentMonthOrder();
        Task<List<GarmentsProduction>> GetSewProduction();
        Task<List<GarmentsLine>> GetSewingHourlyProductionAndDHU(DateTime productionDate);
    }
}
