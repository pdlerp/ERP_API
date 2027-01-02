using ERP_API.Models;

namespace ERP_API.Interfaces;

public interface IBTLService
{
    Task<BTLExportSummary?> GetExportSummary(int userID, int reportTypeID, int yearID, int unitID, CancellationToken token);
}
