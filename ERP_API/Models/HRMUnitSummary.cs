namespace ERP_API.Models
{
    public class HRMUnitSummary
    {
        public string CompanyName { get; set; } = string.Empty;
        public int UnitID { get; set; }
        public string UnitName { get; set; } = string.Empty;
        public int EmployeeCount { get; set; }
        public decimal SalaryAmount { get; set; }
    }
}
