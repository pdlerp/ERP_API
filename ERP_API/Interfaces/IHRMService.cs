using ERP_API.Models;

namespace ERP_API.Interfaces
{
    public interface IHRMService
    {
        Task<HRMSalarySummary?> GetSalarySummary();
        Task<List<HRMPayrollComposition>> GetPayrollComposition();
        Task<List<HRMPayrollTrend>> GetPayrollTrend();
        Task<List<HRMUnitSummary>> GetUnitWiseSalarySummary();
    }
}
