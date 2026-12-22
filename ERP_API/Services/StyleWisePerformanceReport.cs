using Dapper;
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

        internal static async Task<List<StyleWisePerformance>> GetStylesAsync(DapperContext<DenimFabricSummary> context)
        {
            var snapshot = await GetSnapshotAsync(context);
            return snapshot.Styles.Select(style => style.Summary).ToList();
        }

        internal static async Task<StyleWisePerformanceDetails?> GetOrdersAsync(
            DapperContext<DenimFabricSummary> context, string styleName, string? snapshotId, int? fabricCode)
        {
            ReportSnapshot? snapshot;
            if (string.IsNullOrEmpty(snapshotId))
            {
                snapshot = await GetSnapshotAsync(context);
            }
            else
            {
                var current = _currentSnapshot;
                snapshot = current?.Id == snapshotId ? current : _previousSnapshot;
                if (snapshot == null || snapshot.Id != snapshotId ||
                    DateTimeOffset.UtcNow - snapshot.CreatedAt >= SnapshotDetailLifetime)
                {
                    return null;
                }
            }

            // Older clients send only a name. In that case use the first match in rank order.
            return snapshot.Styles.FirstOrDefault(style => fabricCode.HasValue
                ? style.Summary.FabricCode == fabricCode.Value
                : string.Equals(style.Summary.StyleName, styleName, StringComparison.OrdinalIgnoreCase));
        }

        private static async Task<ReportSnapshot> GetSnapshotAsync(DapperContext<DenimFabricSummary> context)
        {
            var snapshot = _currentSnapshot;
            if (IsFresh(snapshot))
            {
                return snapshot!;
            }

            await SnapshotGate.WaitAsync();
            try
            {
                snapshot = _currentSnapshot;
                if (!IsFresh(snapshot))
                {
                    var id = Guid.NewGuid().ToString("N");
                    var styles = await LoadStylesAsync(context, id);
                    _previousSnapshot = snapshot;
                    snapshot = new ReportSnapshot(id, DateTimeOffset.UtcNow, styles);
                    _currentSnapshot = snapshot;
                }

                return snapshot!;
            }
            finally
            {
                SnapshotGate.Release();
            }
        }

        private static bool IsFresh(ReportSnapshot? snapshot) =>
            snapshot != null && DateTimeOffset.UtcNow - snapshot.CreatedAt < SnapshotRefreshInterval;

        private static async Task<List<StyleWisePerformanceDetails>> LoadStylesAsync(
            DapperContext<DenimFabricSummary> context, string snapshotId)
        {
            var parameters = new { AfterPIID = 47053, MinCompared = 1, ShowAllStyles = false };
            using var results = await context.Connection.QueryMultipleAsync(StyleWisePerformanceQuery.Statement, parameters);
            var summaries = await results.ReadAsync<StyleWisePerformance>();
            var orders = (await results.ReadAsync<StyleWiseOrderPerformance>()).ToLookup(order => order.FabricCode);

            // Preserve the batch's style rankings and newest-first order of completed comparisons.
            var styles = new List<StyleWisePerformanceDetails>();
            foreach (var summary in summaries)
            {
                summary.SnapshotId = snapshotId;
                summary.StyleName = string.IsNullOrWhiteSpace(summary.StyleName)
                    ? $"FABCODE {summary.FabricCode}"
                    : summary.StyleName.Trim();
                styles.Add(new StyleWisePerformanceDetails
                {
                    Summary = summary,
                    Orders = orders[summary.FabricCode].ToList()
                });
            }

            return styles;
        }

        private sealed record ReportSnapshot(string Id, DateTimeOffset CreatedAt, List<StyleWisePerformanceDetails> Styles);
    }
}
