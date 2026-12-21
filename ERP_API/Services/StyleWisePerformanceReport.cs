using Dapper;
using ERP_API.Models;
using System.Globalization;
using System.Text;

namespace ERP_API.Services
{
    internal static class StyleWisePerformanceReport
    {
        private const int ProcedureBatchSize = 24;
        private const int ProcedureBatchTimeoutSeconds = 90;
        private const decimal YardsPerMeter = 1.0936m;
        private static readonly TimeSpan SnapshotRefreshInterval = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan SnapshotDetailLifetime = TimeSpan.FromMinutes(15);
        private static readonly SemaphoreSlim SnapshotGate = new(1, 1);
        private static volatile ReportSnapshot? _currentSnapshot;
        private static volatile ReportSnapshot? _previousSnapshot;

        private static readonly string LatestOrdersQuery = $@"
            WITH PostCostingVersions AS
            (
                SELECT
                    LTRIM(RTRIM(F.STYLE_NAME)) AS StyleName,
                    LTRIM(RTRIM(SO.SO_NO)) AS SoNo,
                    M.PCOSTID AS PostCostId,
                    M.TRNSDATE AS PostCostingDate,
                    ROW_NUMBER() OVER
                    (
                        PARTITION BY LTRIM(RTRIM(F.STYLE_NAME)), LTRIM(RTRIM(SO.SO_NO))
                        ORDER BY M.PCOSTID DESC
                    ) AS VersionNumber
                FROM {DBSource.PDLERP}..COS_POSTCOSTING_MASTER M
                INNER JOIN {DBSource.PDLERP}..RND_PRODUCTION_ORDER PO ON PO.POID = M.SO_NO
                INNER JOIN {DBSource.PDLERP}..COM_EX_PI_DETAILS SO ON SO.TRNSID = PO.ORDERNO
                    AND SO.SO_STATUS = 1 AND ISNULL(SO.IS_DELETED, 0) = 0
                INNER JOIN {DBSource.PDLERP}..COM_EX_FABSTYLE FS ON FS.STYLEID = SO.STYLEID
                INNER JOIN {DBSource.PDLERP}..RND_FABRICINFO F ON F.FABCODE = FS.FABCODE
                WHERE ISNULL(M.REJECT, 0) = 0
                  AND NULLIF(LTRIM(RTRIM(F.STYLE_NAME)), '') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(SO.SO_NO)), '') IS NOT NULL
                  AND (@StyleName IS NULL OR LTRIM(RTRIM(F.STYLE_NAME)) = @StyleName)
            ),
            LatestSalesOrders AS
            (
                SELECT StyleName, SoNo, PostCostId, PostCostingDate,
                    ROW_NUMBER() OVER
                    (
                        PARTITION BY StyleName
                        ORDER BY PostCostingDate DESC, PostCostId DESC, SoNo DESC
                    ) AS OrderNumber
                FROM PostCostingVersions
                WHERE VersionNumber = 1
            )
            SELECT StyleName, SoNo, PostCostId, PostCostingDate
            FROM LatestSalesOrders
            WHERE OrderNumber <= 10
            ORDER BY StyleName, OrderNumber;";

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
                .OrderByDescending(value => value.CostSavingPercentage)
                .ThenBy(value => value.StyleName, StringComparer.OrdinalIgnoreCase)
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
            var costs = await ReadReportCostsAsync(context, orders.Select(value => value.PostCostId).Distinct().ToArray());
            var styles = new Dictionary<string, StyleWisePerformanceDetails>(StringComparer.OrdinalIgnoreCase);

            foreach (var style in orders.GroupBy(value => value.StyleName, StringComparer.OrdinalIgnoreCase))
            {
                var validOrders = new List<StyleWiseOrderPerformance>();
                foreach (var order in style)
                {
                    if (!costs.TryGetValue(order.PostCostId, out var amounts) ||
                        amounts.PreCostPerMtr is not decimal preCost || amounts.PostCostPerMtr is not decimal postCost)
                    {
                        continue;
                    }

                    var percentage = GetSavingPercentage(preCost, postCost);
                    validOrders.Add(new StyleWiseOrderPerformance
                    {
                        SoNo = order.SoNo,
                        PostCostingDate = order.PostCostingDate,
                        PreCostPerMtr = preCost,
                        PostCostPerMtr = postCost,
                        CostSavingPerMtr = preCost - postCost,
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
            Divide((preCost - postCost) * 100m, preCost);

        private static async Task<Dictionary<int, MeterCosts>> ReadReportCostsAsync(
            DapperContext<DenimFabricSummary> context, int[] postCostIds)
        {
            var costs = new Dictionary<int, MeterCosts>(postCostIds.Length);
            if (postCostIds.Length == 0)
            {
                return costs;
            }

            var connection = context.Connection;
            await connection.OpenAsync();
            try
            {
                foreach (var batch in postCostIds.Chunk(ProcedureBatchSize))
                {
                    var command = new StringBuilder("SET NOCOUNT ON;\n");
                    var parameters = new DynamicParameters();
                    for (int index = 0; index < batch.Length; index++)
                    {
                        command.Append("EXEC ").Append(DBSource.PDLERP)
                            .Append(".dbo.rptPostCosting_New @iPcostID = @PostCostId").Append(index).AppendLine(";");
                        parameters.Add("PostCostId" + index, batch[index]);
                    }

                    using var results = await connection.QueryMultipleAsync(command.ToString(), parameters,
                        commandTimeout: ProcedureBatchTimeoutSeconds);
                    foreach (int postCostId in batch)
                    {
                        // Dapper dynamic rows preserve the exact column spelling. The procedure
                        // returns both CERTIFICATION_COST and certification_cost.
                        var rows = (await results.ReadAsync()).Cast<IDictionary<string, object>>()
                            .Where(row => Amount(row, "PCOSTID") == postCostId)
                            .ToList();
                        if (rows.Count > 0)
                        {
                            costs.Add(postCostId, CalculateMeterCosts(rows));
                        }
                    }
                }
            }
            finally
            {
                await connection.CloseAsync();
            }

            return costs;
        }

        internal static MeterCosts CalculateMeterCosts(IReadOnlyList<IDictionary<string, object>> rows)
        {
            // The report header uses the first result row. Its yarn and consumption
            // sums span the report rows filtered by the selected PCOSTID.
            var header = rows[0];
            var csid = Amount(header, "CSID");
            var greyPicks = Amount(header, "GRPPI");
            var finishedPicks = Amount(header, "FNPPI");
            var contraction = Divide(finishedPicks - greyPicks, finishedPicks) * 100m;
            var finishedRatio = (100m - contraction) / 100m;

            var preGrey = Divide(Amount(header, "LOOMSPEED_COS") * (Amount(header, "EFFICIENCY_COS") / 100m) * 1440m,
                36m * greyPicks);
            var preElite = preGrey * finishedRatio * .95m;
            var preOverhead = csid switch
            {
                > 258154 => Amount(header, "PreCostOverHead"),
                > 0 => Divide(Divide(24000m, preElite), Amount(header, "CONV_RATE")),
                _ => null
            };

            var postGrey = Divide(Amount(header, "AVG_RPM") * (Amount(header, "AVG_EFF") / 100m) * 1440m,
                36m * greyPicks);
            var production = Amount(header, "PRODUCTION_QTY");
            var postElite = postGrey * finishedRatio * Divide(production, Amount(header, "Length_OUT") * YardsPerMeter);
            var numberOfLooms = Amount(header, "PCOSTID") switch
            {
                > 14794 => Amount(header, "NUMBER_OF_LOOM"),
                > 14054 => 252m,
                _ => 240m
            };
            var postOverhead = Divide(
                Divide(Divide(Amount(header, "OVERHEAD"), numberOfLooms) / 30m, postElite),
                Amount(header, "CONVERSION_RATE"));

            var orderQuantity = Amount(header, "ORDER_QTY");
            var upcharge = orderQuantity.HasValue ? orderQuantity < 10000m ? Amount(header, "UPCHARGE") : 0m : null;
            var sampleCost = Amount(header, "COMSAMPLECOST");
            var cfrCost = Amount(header, "CFRCOST");
            var printingCost = Amount(header, "PRINTINGCOST");
            var certificationCost = Amount(header, "CERTIFICATION_COST");

            var preSubtotal = SumOrNull(rows.Select(row => Amount(row, "pre_cost"))) +
                Amount(header, "DYEINGCOST") + Amount(header, "SIZINGCOST") + certificationCost;
            var preRawMaterials = preSubtotal + printingCost + Amount(header, "FINISHCOST");
            var preCostPerYard = (preRawMaterials + preOverhead) + sampleCost + upcharge + cfrCost +
                Amount(header, "PRE_ETP_COST");

            var postCertificationCost = Divide(certificationCost,
                SumOrNull(rows.Select(row => Amount(row, "COS_CONSUMP")))) *
                SumOrNull(rows.Select(row => Divide(Amount(row, "CONSUMPTION"), Amount(row, "PRODUCTION_QTY"))));
            var postSubtotal = SumOrNull(rows.Select(row => Amount(row, "AMOUNT_YDS"))) +
                Amount(header, "D_COST_YDS") + Amount(header, "S_COST_YDS") + postCertificationCost;
            var finishingCost = Amount(header, "F_COST_YDS");
            var roundedFinishingCost = finishingCost.HasValue ? Math.Round(finishingCost.Value, 2) : (decimal?)null;
            var postRawMaterials = postSubtotal + printingCost + roundedFinishingCost;
            var postCostPerYard = (postRawMaterials + postOverhead) + upcharge + sampleCost + cfrCost +
                Amount(header, "POST_ETP_COST");

            return new MeterCosts(preCostPerYard * YardsPerMeter, postCostPerYard * YardsPerMeter);
        }

        private static decimal? Amount(IDictionary<string, object> row, string column)
        {
            if (!row.TryGetValue(column, out var value))
            {
                throw new InvalidOperationException($"rptPostCosting_New did not return the {column} column.");
            }

            return value == null || value is DBNull ? null : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }

        private static decimal? Divide(decimal? numerator, decimal? denominator) =>
            denominator == 0 ? null : numerator / denominator;

        private static decimal? SumOrNull(IEnumerable<decimal?> values)
        {
            decimal? sum = null;
            foreach (var value in values)
            {
                if (value.HasValue)
                {
                    sum = (sum ?? 0m) + value;
                }
            }
            return sum;
        }

        internal sealed record MeterCosts(decimal? PreCostPerMtr, decimal? PostCostPerMtr);

        private sealed record ReportSnapshot(string Id, DateTimeOffset CreatedAt,
            Dictionary<string, StyleWisePerformanceDetails> Styles);

        private sealed class OrderCandidate
        {
            public string StyleName { get; set; } = string.Empty;
            public string SoNo { get; set; } = string.Empty;
            public int PostCostId { get; set; }
            public DateTime? PostCostingDate { get; set; }
        }
    }
}
