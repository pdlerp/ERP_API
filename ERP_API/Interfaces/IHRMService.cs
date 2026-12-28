using ERP_API.Models;

namespace ERP_API.Interfaces
{
    public interface IHRMService
    {
        Task<HRMSalarySummary?> GetSalarySummary();
        Task<List<HRMUnitSummary>> GetUnitWiseSalarySummary();
    }
}
