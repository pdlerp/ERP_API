namespace ERP_API.Models
{
    public class ProductionTrendPoint
    {
        public DateTime Month { get; set; }
        public decimal Warping { get; set; }
        public decimal Dyeing { get; set; }
        public decimal LCB { get; set; }
        public decimal Sizing { get; set; }
        public decimal Weaving { get; set; }
        public decimal Finishing { get; set; }
        public decimal Inspection { get; set; }
    }
}
