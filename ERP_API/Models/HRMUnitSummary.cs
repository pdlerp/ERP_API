namespace ERP_API.Models
{
    public class HRMUnitSummary
    {
        public int SalaryMonth { get; set; }
        public int SalaryYear { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public int CompanyID { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public int UnitID { get; set; }
        public string UnitName { get; set; } = string.Empty;
        public int EmployeeCount { get; set; }
        public int CompanyEmployeeCount { get; set; }
        public int TotalEmployeeCount { get; set; }
        public decimal SalaryAmount { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal HouseRent { get; set; }
        public decimal MedicalAllowance { get; set; }
        public decimal ConveyanceAllowance { get; set; }
        public decimal FoodingAllowance { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal OTHours { get; set; }
        public decimal OTAmount { get; set; }
        public decimal ExtraOTHours { get; set; }
        public decimal ExtraOTAmount { get; set; }
        public decimal TotalDays { get; set; }
        public decimal PresentDays { get; set; }
        public decimal LeaveDays { get; set; }
        public decimal? LeavePercent { get; set; }
        public decimal AbsentDays { get; set; }
        public decimal? AbsentPercent { get; set; }
        public decimal AdvanceDed { get; set; }
        public decimal AbsentDed { get; set; }
        public decimal LWADed { get; set; }
        public decimal TaxDed { get; set; }
        public decimal LoanDed { get; set; }
        public decimal PFDed { get; set; }
        public decimal Penalti { get; set; }
        public decimal LateDed { get; set; }
        public decimal StampFee { get; set; }
        public decimal EODed { get; set; }
    }
}
