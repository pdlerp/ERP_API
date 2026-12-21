namespace ERP_API.Models
{
    public sealed class StyleWisePerformance
    {
        public string StyleName { get; init; } = string.Empty;
        public string SnapshotId { get; init; } = string.Empty;
        internal int FabricCode { get; init; }
        public decimal? TotalOrderQty { get; init; }
        public decimal? AvgPreCostPerMtr { get; init; }
        public decimal? AvgPostCostPerMtr { get; init; }
        public decimal? CostSavingPercentage { get; init; }
        public int TotalOrders { get; init; }
        public int BetterPerformingOrders { get; init; }
        public int UnderperformingOrders { get; init; }
    }

    public sealed class StyleWiseOrderPerformance
    {
        public string SoNo { get; init; } = string.Empty;
        public DateTime? PostCostingDate { get; init; }
        public decimal? PreCostPerMtr { get; init; }
        public decimal? PostCostPerMtr { get; init; }
        public decimal? CostSavingPerMtr { get; init; }
        public decimal? CostSavingPercentage { get; init; }
        public string PerformanceStatus { get; init; } = string.Empty;
    }

    public sealed class StyleWisePerformanceDetails
    {
        public StyleWisePerformance Summary { get; init; } = new();
        public List<StyleWiseOrderPerformance> Orders { get; init; } = new();
    }
}
