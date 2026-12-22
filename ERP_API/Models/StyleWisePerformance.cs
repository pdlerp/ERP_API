namespace ERP_API.Models
{
    public sealed class StyleWisePerformance
    {
        public string StyleName { get; internal set; } = string.Empty;
        public string SnapshotId { get; internal set; } = string.Empty;
        public int FabricCode { get; init; }
        public string RankGroup { get; init; } = string.Empty;
        public int? GroupRank { get; init; }
        public int OrdersFound { get; init; }
        public int Unpaired { get; init; }
        public decimal? TotalOrderQty { get; init; }
        public decimal? AvgPreCostPerMtr { get; init; }
        public decimal? AvgPostCostPerMtr { get; init; }
        public decimal? AvgSavingPerMtr { get; init; }
        public decimal? ChangeInSavingPerMtr { get; init; }
        public decimal? CostSavingPercentage { get; init; }
        public int TotalOrders { get; init; }
        public int BetterPerformingOrders { get; init; }
        public int UnderperformingOrders { get; init; }
        public int AtPreCost { get; init; }
    }

    public sealed class StyleWiseOrderPerformance
    {
        internal int FabricCode { get; init; }
        public int RecencyRank { get; init; }
        public string SoNo { get; init; } = string.Empty;
        public int PiId { get; init; }
        public string PiNo { get; init; } = string.Empty;
        public DateTime? PiDate { get; init; }
        public int TransactionId { get; init; }
        public int? CostId { get; init; }
        public int? PostCostId { get; init; }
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
