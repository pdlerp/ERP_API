using ERP_API.Models;

namespace ERP_API.Interfaces
{
    public interface IDenimFabricService
    {
        Task<DenimFabricSummary?> GetSummary();
        Task<List<MarketingTeamStatus>> GetMarketingTeamStatus();
        Task<List<DailyDeliveryStatus>> GetLastSevenDaysDelivery();
    }
}
