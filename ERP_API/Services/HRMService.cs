using ERP_API.Interfaces;
using ERP_API.Models;

namespace ERP_API.Services
{
    public class HRMService : IHRMService
    {
        private readonly DapperContext<HRMUnitSummary> _context;

        public HRMService(DapperContext<HRMUnitSummary> context)
        {
            _context = context;
        }

        public async Task<HRMSalarySummary?> GetSalarySummary()
        {
            string query = $@"
                DECLARE @LastMonth date = DATEADD(MONTH, -1, GETDATE());

                SELECT a.SalaryMonth, a.SalaryYear,
                    MonthName     = FORMAT(@LastMonth, 'MMMM', 'en-US'),
                    TotalEmployee = COUNT(DISTINCT a.EmployeeID),
                    TotalUnit     = COUNT(DISTINCT a.UnitID),
                    TotalCompany  = COUNT(DISTINCT u.CompanyID),
                    TotalSalary   = SUM(ISNULL(a.NetPaymentBank, 0) + ISNULL(a.NetPaymentCash, 0))
                FROM {DBSource.PDLHRM}..pay_MonthlySalary a
                INNER JOIN {DBSource.PDLHRM}..bas_UnitInfo u ON u.UnitID = a.UnitID
                WHERE a.SalaryMonth = MONTH(@LastMonth)
                  AND a.SalaryYear = YEAR(@LastMonth)
                GROUP BY a.SalaryMonth, a.SalaryYear;";

            return await _context.GetSingleDataAsync<HRMSalarySummary>(query);
        }

        public async Task<List<HRMUnitSummary>> GetUnitWiseSalarySummary()
        {
            // Employee count and salary are sample values per unit.
            string query = $@"
                SELECT B.CompanyName, A.UnitID, A.UnitName, 100 AS EmployeeCount, 1000 AS SalaryAmount
                FROM {DBSource.PDLHRM}..bas_UnitInfo A
                INNER JOIN {DBSource.PDLHRM}..bas_Company B ON A.CompanyID = B.CompanyID AND B.CompanyID <> 7
                ORDER BY B.CompanyName, A.UnitID";

            return await _context.GetDataAsync<HRMUnitSummary>(query);
        }
    }
}
