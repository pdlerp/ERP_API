namespace ERP_API.Models
{
    public class ProductionOverview
    {
        public DateTime EntryDate { get; set; }
        public decimal RopeWarpingLength { get; set; }
        public decimal DirectEkruWarpingLength { get; set; }
        public decimal SectionalWarpingLength { get; set; }
        public decimal MorissonDyeingLength { get; set; }
        public decimal SmartTechDyeingLength { get; set; }
        public decimal SlasherDyeingLength { get; set; }
        public decimal LCBProcessLength { get; set; }
        public decimal SizingLenghPerBeam { get; set; }
        public decimal AirjetDoffLength { get; set; }
        public decimal RappierDoffLength { get; set; }
        public decimal FinLength { get; set; }
        public decimal Length_YDS { get; set; }
    }
}
