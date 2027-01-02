using Dapper;
using ERP_API.Interfaces;
using ERP_API.Models;

namespace ERP_API.Services;

public class BTLService : IBTLService
{
    private readonly DapperContext<BTLExportSummary> _context;

    public BTLService(DapperContext<BTLExportSummary> context)
    {
        _context = context;
    }

    public async Task<BTLExportSummary?> GetExportSummary(int userID, int reportTypeID, int yearID, int unitID, CancellationToken token)
    {
        // Project 4 and the export dashboard roles from BTLERP's DashboardSettings.js.
        string permission = $@"
            SELECT TOP (1) 1
            FROM {DBSource.ERPUSERDB}..UserRolePermission P
            INNER JOIN {DBSource.ERPUSERDB}..UserList U ON U.UserID = P.UserID AND U.IsActive = 1
            WHERE P.ProjectID = 4 AND P.UserID = @UserID
              AND P.UserRoleID IN (1,40,20,75,79,74,41,113,72,76,102);";

        var connection = _context.Connection;
        var access = new CommandDefinition(permission, new { userID }, cancellationToken: token);
        if (await connection.ExecuteScalarAsync<int>(access) != 1)
            return null;

        string query = $@"
            SELECT UnitID, COALESCE(NULLIF(ShortUnitName, ''), UnitName) AS UnitName
            FROM {DBSource.BTLERP}..bas_UnitInfo
            WHERE IsActive = 1 AND UnitID IN (101,102)
            ORDER BY UnitID;";

        // One row per month and zone supplies both charts and the totals without rounding in millions.
        if (reportTypeID == 1)
        {
            // Sum the PI quantities for each LC before adding its value to the zone.
            query += $@"
                SELECT MONTH(A.LCDate) AS MonthNo, B.ZoneID,
                       ISNULL(Z.ZoneName, 'Unassigned') AS ZoneName, COUNT(*) AS RecordCount,
                       SUM(A.LCValue) AS TotalValue, SUM(Q.Qty) AS QtyKg
                FROM {DBSource.BTLERP}..exp_LCDetails A
                LEFT JOIN {DBSource.BTLERP}..bas_BuyerNSupplier B ON B.BuyerID = A.BuyerID
                LEFT JOIN {DBSource.BTLERP}..bas_Zone Z ON Z.ZoneID = B.ZoneID
                OUTER APPLY (
                    SELECT SUM(D.Qty) AS Qty
                    FROM {DBSource.BTLERP}..exp_PIInfoD D WHERE D.LCID = A.LCID
                ) Q
                WHERE A.LCDate >= @StartDate AND A.LCDate < @EndDate
                  AND (@UnitID = 0 OR A.UnitID = @UnitID)
                GROUP BY MONTH(A.LCDate), B.ZoneID, Z.ZoneName;";
        }
        else
        {
            // BTLERP counts PI detail lines and values each at its own rate.
            query += $@"
                SELECT MONTH(A.PIDate) AS MonthNo, B.ZoneID,
                       ISNULL(Z.ZoneName, 'Unassigned') AS ZoneName, COUNT(*) AS RecordCount,
                       SUM(D.Qty * D.Rate) AS TotalValue, SUM(D.Qty) AS QtyKg
                FROM {DBSource.BTLERP}..exp_PIInfoM A
                INNER JOIN {DBSource.BTLERP}..exp_PIInfoD D ON D.PIID = A.PIID
                LEFT JOIN {DBSource.BTLERP}..bas_BuyerNSupplier B ON B.BuyerID = A.BuyerID
                LEFT JOIN {DBSource.BTLERP}..bas_Zone Z ON Z.ZoneID = B.ZoneID
                WHERE A.PIDate >= @StartDate AND A.PIDate < @EndDate
                  AND (@UnitID = 0 OR A.UnitID = @UnitID)
                GROUP BY MONTH(A.PIDate), B.ZoneID, Z.ZoneName;";
        }

        var startDate = new DateTime(yearID, 1, 1);
        var command = new CommandDefinition(query, new { startDate, endDate = startDate.AddYears(1), unitID },
            cancellationToken: token);
        using var result = await connection.QueryMultipleAsync(command);
        return new BTLExportSummary
        {
            Units = (await result.ReadAsync<BTLUnit>()).ToList(),
            Rows = (await result.ReadAsync<BTLExportRow>()).ToList()
        };
    }
}
