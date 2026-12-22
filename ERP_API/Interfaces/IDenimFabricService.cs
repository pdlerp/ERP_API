using ERP_API.Models;

namespace ERP_API.Interfaces
{
    public interface IDenimFabricService
    {
        Task<DenimFabricSummary?> GetSummary();
        Task<List<MarketingTeamStatus>> GetMarketingTeamStatus();
        Task<List<DailyDeliveryStatus>> GetLastSevenDaysDelivery();
        Task<List<LCDetailsReport>> GetTop10Brands();
        Task<List<LCDetailsReport>> GetTop10Buyers();
        Task<ProductionOverview?> GetProductionOverview(DateTime entryDate);
        Task<List<ProductionTrendPoint>> GetProductionTrend(DateTime entryDate);
        Task<List<BuyerOutstanding>> GetBuyerOutstanding();
        Task<List<StyleWisePerformance>> GetStyleWisePerformance();
        Task<StyleWisePerformanceDetails?> GetStyleWiseOrderPerformance(
            string styleName, string? snapshotId, int? fabricCode = null);
    }
}
