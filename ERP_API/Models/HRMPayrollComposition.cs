namespace ERP_API.Models
{
    public class HRMPayrollComposition
    {
        public int SalaryMonth { get; set; }
        public int SalaryYear { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal? Amount { get; set; }
        public decimal? AmountInMillions { get; set; }
        public decimal Percentage { get; set; }
        public decimal? TotalNetPayable { get; set; }
    }
}
