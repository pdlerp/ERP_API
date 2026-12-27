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
