namespace ERP_API.Models
{
    public class HRMSalarySummary
    {
        public int SalaryMonth { get; set; }
        public int SalaryYear { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public int TotalEmployee { get; set; }
        public int TotalUnit { get; set; }
        public int TotalCompany { get; set; }
        public decimal TotalSalary { get; set; }
    }
}
