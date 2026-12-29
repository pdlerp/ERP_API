using ERP_API.Models;

namespace ERP_API.Interfaces
{
    public interface IHRMService
    {
        Task<bool> CanAccessHRM(int userId, int employeeId);
        Task<HRMSalarySummary?> GetSalarySummary(DateTime? period = null);
        Task<List<HRMPayrollComposition>> GetPayrollComposition(DateTime? period = null);
        Task<List<HRMPayrollTrend>> GetPayrollTrend(DateTime? period = null, int? companyId = null);
        Task<List<HRMUnitSummary>> GetUnitWiseSalarySummary(DateTime? period = null);
    }
}
