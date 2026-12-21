using ERP_API.Models;

namespace ERP_API.Services
{
    internal static class StyleWisePerformanceReport
    {
        private static readonly TimeSpan SnapshotRefreshInterval = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan SnapshotDetailLifetime = TimeSpan.FromMinutes(15);
        private static readonly SemaphoreSlim SnapshotGate = new(1, 1);
        private static volatile ReportSnapshot? _currentSnapshot;
        private static volatile ReportSnapshot? _previousSnapshot;

        private static readonly string LatestOrdersQuery = $@"
            WITH OrderList AS
            (
                SELECT C.FABCODE, B.COSTID, B.TRNSID, LTRIM(RTRIM(B.SO_NO)) AS SoNo,
                    CASE WHEN B.UNIT = 6 THEN B.QTY * 1.0936 ELSE B.QTY END AS OrderQtyYds
                FROM {DBSource.PDLERP}..COM_EX_PIMASTER A
                INNER JOIN {DBSource.PDLERP}..COM_EX_PI_DETAILS B ON A.PIID = B.PIID AND B.SO_STATUS = 1
                INNER JOIN {DBSource.PDLERP}..COM_EX_FABSTYLE C ON B.STYLEID = C.STYLEID
                WHERE A.PIID > 53405 AND B.COSTID IS NOT NULL AND C.FABCODE IS NOT NULL
                    AND ISNULL(B.IS_DELETED, 0) = 0 AND NULLIF(LTRIM(RTRIM(B.SO_NO)), '') IS NOT NULL
            ),
            Top5Style AS
            (
                SELECT TOP (5) FABCODE, SUM(OrderQtyYds) AS TotalOrderQty
                FROM OrderList
                GROUP BY FABCODE
                ORDER BY SUM(OrderQtyYds) DESC, FABCODE
            ),
            SelectedStyles AS
            (
                SELECT T.FABCODE, T.TotalOrderQty, LTRIM(RTRIM(F.STYLE_NAME)) AS StyleName
                FROM Top5Style T
                INNER JOIN {DBSource.PDLERP}..RND_FABRICINFO F ON T.FABCODE = F.FABCODE
                WHERE NULLIF(LTRIM(RTRIM(F.STYLE_NAME)), '') IS NOT NULL
                    AND (@StyleName IS NULL OR LTRIM(RTRIM(F.STYLE_NAME)) = @StyleName)
            ),
            EligibleOrders AS
            (
                SELECT O.FABCODE, O.SoNo, MAX(O.TRNSID) AS TRNSID
                FROM OrderList O
                INNER JOIN SelectedStyles S ON O.FABCODE = S.FABCODE
                WHERE EXISTS
                (
                    SELECT 1
                    FROM {DBSource.PDLERP}..RND_PRODUCTION_ORDER PO
                    INNER JOIN {DBSource.PDLERP}..COS_POSTCOSTING_MASTER CO ON PO.POID = CO.SO_NO
                    WHERE PO.ORDERNO = O.TRNSID AND CO.REJECT = 0 AND CO.PRODUCTION_QTY > 0
                )
                GROUP BY O.FABCODE, O.SoNo
            ),
            RankedOrders AS
            (
                SELECT FABCODE, SoNo, TRNSID,
                    ROW_NUMBER() OVER (PARTITION BY FABCODE ORDER BY TRNSID DESC, SoNo) AS SL
                FROM EligibleOrders
            ),
            CostedOrders AS
            (
                SELECT R.FABCODE, R.SoNo, R.SL, B.TRNSDATE AS PostCostingDate,
                    CAST(C.Total_Cost_Per_Yard * 1.0936 AS decimal(18,4)) AS PreCostPerMtr,
                    CAST(D.Total_Cost_Per_Meter AS decimal(18,4)) AS PostCostPerMtr,
                    CAST(C.Total_Cost_Per_Yard * 1.0936 - D.Total_Cost_Per_Meter AS decimal(18,4)) AS CostSavingPerMtr,
                    CAST((C.Total_Cost_Per_Yard * 1.0936 - D.Total_Cost_Per_Meter) * 100.0 /
                        NULLIF(C.Total_Cost_Per_Yard * 1.0936, 0) AS decimal(18,2)) AS CostSavingPercentage
                FROM RankedOrders R
                INNER JOIN OrderList A ON A.TRNSID = R.TRNSID AND A.FABCODE = R.FABCODE AND A.SoNo = R.SoNo
                CROSS APPLY
                (
                    SELECT TOP (1) CO.PCOSTID, CO.TRNSDATE
                    FROM {DBSource.PDLERP}..RND_PRODUCTION_ORDER PO
                    INNER JOIN {DBSource.PDLERP}..COS_POSTCOSTING_MASTER CO ON PO.POID = CO.SO_NO
                    WHERE PO.ORDERNO = R.TRNSID AND CO.REJECT = 0 AND CO.PRODUCTION_QTY > 0
                    ORDER BY CO.TRNSDATE DESC, CO.PCOSTID DESC
                ) B
                OUTER APPLY {DBSource.PDLERP}.dbo.fn_PDL_PreCostingInfo(A.COSTID) C
                OUTER APPLY {DBSource.PDLERP}.dbo.fn_PDL_PostCostingInfo(B.PCOSTID) D
                WHERE R.SL <= 5
            )
            SELECT S.StyleName, S.FABCODE AS FabricCode, S.TotalOrderQty,
                O.SoNo, O.PostCostingDate, O.PreCostPerMtr, O.PostCostPerMtr, O.CostSavingPerMtr, O.CostSavingPercentage
            FROM SelectedStyles S
            INNER JOIN CostedOrders O ON S.FABCODE = O.FABCODE
            ORDER BY S.TotalOrderQty DESC, S.FABCODE, O.SL;";
        internal static async Task<List<StyleWisePerformance>> GetStylesAsync(DapperContext<DenimFabricSummary> context)
        {
            var snapshot = _currentSnapshot;
            if (!IsFresh(snapshot))
            {
                await SnapshotGate.WaitAsync();
                try
                {
                    snapshot = _currentSnapshot;
                    if (!IsFresh(snapshot))
                    {
                        var id = Guid.NewGuid().ToString("N");
                        var styles = await LoadStylesAsync(context, null, id);
                        _previousSnapshot = snapshot;
                        snapshot = new ReportSnapshot(id, DateTimeOffset.UtcNow, styles);
                        _currentSnapshot = snapshot;
                    }
                }
                finally
                {
                    SnapshotGate.Release();
                }
            }

            return snapshot!.Styles.Values
                .Select(value => value.Summary)
                .OrderByDescending(value => value.TotalOrderQty)
                .ThenBy(value => value.FabricCode)
                .ToList();
        }

        internal static async Task<StyleWisePerformanceDetails?> GetOrdersAsync(
            DapperContext<DenimFabricSummary> context, string styleName, string? snapshotId)
        {
            var current = _currentSnapshot;
            if (!string.IsNullOrEmpty(snapshotId))
            {
                var selected = current?.Id == snapshotId ? current : _previousSnapshot;
                if (selected?.Id != snapshotId || DateTimeOffset.UtcNow - selected.CreatedAt >= SnapshotDetailLifetime)
                {
                    return null;
                }

                return selected.Styles.GetValueOrDefault(styleName);
            }

            if (IsFresh(current))
            {
                return current!.Styles.GetValueOrDefault(styleName);
            }

            var styles = await LoadStylesAsync(context, styleName, string.Empty);
            return styles.GetValueOrDefault(styleName);
        }

        private static bool IsFresh(ReportSnapshot? snapshot) =>
            snapshot != null && DateTimeOffset.UtcNow - snapshot.CreatedAt < SnapshotRefreshInterval;

        private static async Task<Dictionary<string, StyleWisePerformanceDetails>> LoadStylesAsync(
            DapperContext<DenimFabricSummary> context, string? styleName, string snapshotId)
        {
            var orders = await context.GetDataAsync<OrderCandidate>(LatestOrdersQuery, new { StyleName = styleName });
            var styles = new Dictionary<string, StyleWisePerformanceDetails>(StringComparer.OrdinalIgnoreCase);

            foreach (var style in orders.GroupBy(value => value.StyleName, StringComparer.OrdinalIgnoreCase))
            {
                // The detail route identifies a style by its name, so use one FABCODE
                // cohort if the display name is shared by more than one fabric code.
                var rankedStyle = style.OrderByDescending(order => order.TotalOrderQty)
                    .ThenBy(order => order.FabricCode).First();
                var orderGroups = style.Where(order => order.FabricCode == rankedStyle.FabricCode)
                    .GroupBy(order => order.SoNo, StringComparer.OrdinalIgnoreCase);

                var validOrders = new List<StyleWiseOrderPerformance>();
                foreach (var orderRows in orderGroups)
                {
                    var order = orderRows.First();
                    if (order.PreCostPerMtr is not decimal preCost || order.PostCostPerMtr is not decimal postCost ||
                        orderRows.Any(row => row.PreCostPerMtr != preCost || row.PostCostPerMtr != postCost ||
                            row.CostSavingPerMtr != order.CostSavingPerMtr || row.CostSavingPercentage != order.CostSavingPercentage))
                    {
                        continue;
                    }

                    var percentage = order.CostSavingPercentage;
                    validOrders.Add(new StyleWiseOrderPerformance
                    {
                        SoNo = orderRows.Key,
                        PostCostingDate = order.PostCostingDate,
                        PreCostPerMtr = preCost,
                        PostCostPerMtr = postCost,
                        CostSavingPerMtr = order.CostSavingPerMtr,
                        CostSavingPercentage = percentage,
                        PerformanceStatus = percentage switch
                        {
                            > 0 => "Better Performing",
                            < 0 => "Underperforming",
                            0 => "No Variance",
                            _ => "Not Comparable"
                        }
                    });
                }

                decimal? averagePreCost = validOrders.Average(value => value.PreCostPerMtr);
                decimal? averagePostCost = validOrders.Average(value => value.PostCostPerMtr);
                styles.Add(style.Key, new StyleWisePerformanceDetails
                {
                    Summary = new StyleWisePerformance
                    {
                        StyleName = style.Key,
                        SnapshotId = snapshotId,
                        FabricCode = rankedStyle.FabricCode,
                        TotalOrderQty = rankedStyle.TotalOrderQty,
                        AvgPreCostPerMtr = averagePreCost,
                        AvgPostCostPerMtr = averagePostCost,
                        CostSavingPercentage = GetSavingPercentage(averagePreCost, averagePostCost),
                        TotalOrders = validOrders.Count,
                        BetterPerformingOrders = validOrders.Count(value => value.CostSavingPercentage > 0),
                        UnderperformingOrders = validOrders.Count(value => value.CostSavingPercentage < 0)
                    },
                    Orders = validOrders
                });
            }

            return styles;
        }

        private static decimal? GetSavingPercentage(decimal? preCost, decimal? postCost) =>
            preCost == 0 ? null : (preCost - postCost) * 100m / preCost;

        private sealed record ReportSnapshot(string Id, DateTimeOffset CreatedAt,
            Dictionary<string, StyleWisePerformanceDetails> Styles);

        private sealed class OrderCandidate
        {
            public string StyleName { get; set; } = string.Empty;
            public string SoNo { get; set; } = string.Empty;
            public int FabricCode { get; set; }
            public decimal? TotalOrderQty { get; set; }
            public DateTime? PostCostingDate { get; set; }
            public decimal? PreCostPerMtr { get; set; }
            public decimal? PostCostPerMtr { get; set; }
            public decimal? CostSavingPerMtr { get; set; }
            public decimal? CostSavingPercentage { get; set; }
        }
    }
}
