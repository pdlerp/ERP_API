namespace ERP_API.Models
{
    public class GarmentsSummary
    {
        public long CuttingProductionYesterday { get; set; }
        public long CuttingProductionCurrentMonth { get; set; }
        public long SewingProductionYesterday { get; set; }
        public long SewingProductionCurrentMonth { get; set; }
        public long WashYesterday { get; set; }
        public long WashCurrentMonth { get; set; }
        public long FinishingPackingYesterday { get; set; }
        public long FinishingPackingCurrentMonth { get; set; }
        public long GarmentsDeliveryYesterday { get; set; }
        public long GarmentsDeliveryCurrentMonth { get; set; }
    }

    public class GarmentsRanking
    {
        public string Name { get; set; } = string.Empty;
        public long TotalQty { get; set; }
    }

    public class GarmentsOrder
    {
        public string TeamName { get; set; } = string.Empty;
        public string MonthName { get; set; } = string.Empty;
        public long OrderQty { get; set; }
        public decimal TotalValueUSD { get; set; }
    }

    public class GarmentsProduction
    {
        public DateTime ProductionDate { get; set; }
        public long TotalQty { get; set; }
    }

    public class GarmentsLine
    {
        public int LineID { get; set; }
        public string LineNumber { get; set; } = string.Empty;
        public long TargetQty { get; set; }
        public long ProductionQty { get; set; }
        public long DefectQty { get; set; }
        public decimal? DHU { get; set; }
        public decimal? Efficiency { get; set; }
        public long? HourlyTargetQty { get; set; }
        public long OverallTargetQty { get; set; }
        public long OverallProductionQty { get; set; }
        public decimal? OverallEfficiency { get; set; }
        public decimal? OverallDHU { get; set; }
        public long H01Qty { get; set; }
        public long H02Qty { get; set; }
        public long H03Qty { get; set; }
        public long H04Qty { get; set; }
        public long H05Qty { get; set; }
        public long H06Qty { get; set; }
        public long H07Qty { get; set; }
        public long H08Qty { get; set; }
        public long H09Qty { get; set; }
        public long H10Qty { get; set; }
        public long H11Qty { get; set; }
        public long H12Qty { get; set; }
        public long H01DefectQty { get; set; }
        public long H02DefectQty { get; set; }
        public long H03DefectQty { get; set; }
        public long H04DefectQty { get; set; }
        public long H05DefectQty { get; set; }
        public long H06DefectQty { get; set; }
        public long H07DefectQty { get; set; }
        public long H08DefectQty { get; set; }
        public long H09DefectQty { get; set; }
        public long H10DefectQty { get; set; }
        public long H11DefectQty { get; set; }
        public long H12DefectQty { get; set; }
        public string LineChartLabel { get; set; } = string.Empty;
    }
}
