namespace ERP_API.Models
{
    public class HRMPayrollTrend
    {
        public int SalaryYear { get; set; }
        public int SalaryMonth { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public string MonthLabel { get; set; } = string.Empty;
        public int TotalEmployee { get; set; }
        public decimal? GrossSalary { get; set; }
        public decimal? NetPayable { get; set; }
        public decimal? OTPayment { get; set; }
        public decimal? OffDayOT { get; set; }
        public decimal? ExtraOT { get; set; }
        public decimal? TotalOTPayment { get; set; }
        public decimal? GrossSalaryInMillions { get; set; }
        public decimal? NetPayableInMillions { get; set; }
    }
}
