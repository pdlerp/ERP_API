namespace ERP_API.Models
{
    public class DenimFabricSummary
    {
        public int InspectionYesterday { get; set; }
        public int InspectionToday { get; set; }
        public int ReceiveYesterday { get; set; }
        public int ReceiveToday { get; set; }
        public int DeliveryYesterday { get; set; }
        public int DeliveryToday { get; set; }
        public int DeliveryCurrentMonth { get; set; }
        public DateTime? FabricStockDate { get; set; }
        public decimal? TotalFabricStockYds { get; set; }
        public int? TotalFabricStockRolls { get; set; }
    }
}
