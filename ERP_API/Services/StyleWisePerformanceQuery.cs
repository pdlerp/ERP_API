using ERP_API.Models;

namespace ERP_API.Services
{
    internal static class StyleWisePerformanceQuery
    {
        internal static readonly string Statement = $@"
            SET NOCOUNT ON;
            DROP TABLE IF EXISTS #Fab10Orders, #Fab10Styles;

            -- One sales order per FABCODE and SO_NO. Keep its latest transaction.
            -- If the order number is blank, use TRNSID to keep unrelated orders separate.
            ;WITH PIOrders AS
            (
                SELECT A.PIID, A.PINO, A.PIDATE, B.TRNSID, B.COSTID AS CSID,
                       NULLIF(LTRIM(RTRIM(B.SO_NO)), '') AS SO_NO, F.FABCODE
                FROM {DBSource.PDLERP}.dbo.COM_EX_PIMASTER AS A
                JOIN {DBSource.PDLERP}.dbo.COM_EX_PI_DETAILS AS B ON B.PIID = A.PIID
                JOIN {DBSource.PDLERP}.dbo.COM_EX_FABSTYLE AS F ON F.STYLEID = B.STYLEID
                WHERE A.PIID > @AfterPIID
                  AND B.SO_STATUS = 1
                  AND ISNULL(B.IS_DELETED, 0) = 0
                  AND F.FABCODE IS NOT NULL
            ),
            DistinctOrders AS
            (
                SELECT P.*,
                       ROW_NUMBER() OVER
                       (
                           PARTITION BY FABCODE, SO_NO, CASE WHEN SO_NO IS NULL THEN TRNSID END
                           ORDER BY TRNSID DESC, PIID DESC
                       ) AS DetailNo
                FROM PIOrders AS P
            ),
            PreRates AS
            (
                -- Repeated identical rates are one value. Conflicting rates are unavailable.
                SELECT CSID, FABCODE,
                       CASE WHEN MIN(COST_PER_MTR) = MAX(COST_PER_MTR) THEN MAX(COST_PER_MTR) END AS COST_PER_MTR
                FROM {DBSource.PDLERP}.dbo.COS_PRECOSTING_RATE
                GROUP BY CSID, FABCODE
            ),
            PostRates AS
            (
                -- Use the highest PCOSTID once per TRNSID so a repeat costing cannot add orders.
                SELECT TRNSID, PCOSTID,
                       CASE WHEN MIN(POST_COST_PER_MTR) = MAX(POST_COST_PER_MTR)
                            THEN MAX(POST_COST_PER_MTR) END AS POST_COST_PER_MTR,
                       ROW_NUMBER() OVER (PARTITION BY TRNSID ORDER BY PCOSTID DESC) AS CostNo
                FROM {DBSource.PDLERP}.dbo.COS_POSTCOSTING_RATE
                GROUP BY TRNSID, PCOSTID
            ),
            CostedOrders AS
            (
                -- Only a complete pair of positive rates can enter the comparison.
                SELECT O.FABCODE, O.PIID, O.PINO, O.PIDATE, O.SO_NO, O.TRNSID, O.CSID, P.PCOSTID,
                       CAST(C.COST_PER_MTR AS decimal(19,6)) AS COST_PER_MTR,
                       CAST(P.POST_COST_PER_MTR AS decimal(19,6)) AS POST_COST_PER_MTR
                FROM DistinctOrders AS O
                INNER JOIN PreRates AS C ON C.CSID = O.CSID AND C.FABCODE = O.FABCODE
                INNER JOIN PostRates AS P ON P.TRNSID = O.TRNSID AND P.CostNo = 1
                WHERE O.DetailNo = 1
                  AND C.COST_PER_MTR > 0
                  AND P.POST_COST_PER_MTR > 0
            ),
            RecentOrders AS
            (
                -- Number only completed orders. Missing rates never occupy one of the ten places.
                SELECT C.*,
                       ROW_NUMBER() OVER (PARTITION BY FABCODE ORDER BY TRNSID DESC, PIID DESC) AS OrderNo
                FROM CostedOrders AS C
            )
            SELECT R.*, R.COST_PER_MTR - R.POST_COST_PER_MTR AS SavingPerMtr
            INTO #Fab10Orders
            FROM RecentOrders AS R
            WHERE R.OrderNo <= 10;

            -- Use the same paired orders for both averages. Each order contributes one meter.
            ;WITH Totals AS
            (
                SELECT FABCODE, COUNT(*) AS OrdersFound, COUNT(SavingPerMtr) AS Compared,
                       SUM(CASE WHEN SavingPerMtr > 0 THEN 1 ELSE 0 END) AS BelowPreCost,
                       SUM(CASE WHEN SavingPerMtr < 0 THEN 1 ELSE 0 END) AS AbovePreCost,
                       SUM(CASE WHEN SavingPerMtr = 0 THEN 1 ELSE 0 END) AS AtPreCost,
                       CAST(SUM(COST_PER_MTR) AS decimal(22,6)) AS SumPre,
                       CAST(SUM(POST_COST_PER_MTR) AS decimal(22,6)) AS SumPost,
                       AVG(CASE WHEN OrderNo <= 5 THEN SavingPerMtr END) AS Recent5Saving,
                       AVG(CASE WHEN OrderNo > 5 THEN SavingPerMtr END) AS Prior5Saving
                FROM #Fab10Orders
                GROUP BY FABCODE
            ),
            Scores AS
            (
                SELECT T.*,
                       CASE WHEN Compared >= @MinCompared
                            THEN (SumPre - SumPost) * 100.0 / NULLIF(SumPre, 0) END AS PerformancePct
                FROM Totals AS T
            ),
            Ranks AS
            (
                SELECT S.*,
                       ROW_NUMBER() OVER (ORDER BY PerformancePct DESC, Compared DESC, FABCODE) AS BestRank,
                       ROW_NUMBER() OVER (ORDER BY PerformancePct ASC, Compared DESC, FABCODE) AS WorstRank,
                       MIN(PerformancePct) OVER () AS LowestPct
                FROM Scores AS S
                WHERE PerformancePct IS NOT NULL
            ),
            Picks AS
            (
                SELECT FABCODE, PerformancePct,
                       CASE WHEN LowestPct >= 0 AND BestRank <= 10 THEN 'Best'
                            WHEN LowestPct < 0 AND PerformancePct > 0 AND BestRank <= 5 THEN 'Growing'
                            WHEN PerformancePct < 0 AND WorstRank <= 5 THEN 'Lower' END AS RankGroup,
                       CASE WHEN PerformancePct < 0 THEN WorstRank ELSE BestRank END AS GroupRank
                FROM Ranks
            ),
            StyleNames AS
            (
                SELECT FABCODE, MAX(STYLE_NAME) AS STYLE_NAME
                FROM {DBSource.PDLERP}.dbo.RND_FABRICINFO
                GROUP BY FABCODE
            )
            SELECT T.FABCODE, N.STYLE_NAME, T.OrdersFound, T.Compared, T.OrdersFound - T.Compared AS Unpaired,
                   T.BelowPreCost, T.AbovePreCost, T.AtPreCost,
                   CAST(T.SumPre / NULLIF(T.Compared, 0) AS decimal(19,4)) AS AvgPreCostPerMtr,
                   CAST(T.SumPost / NULLIF(T.Compared, 0) AS decimal(19,4)) AS AvgPostCostPerMtr,
                   CAST((T.SumPre - T.SumPost) / NULLIF(T.Compared, 0) AS decimal(19,4)) AS AvgSavingPerMtr,
                   CAST(P.PerformancePct AS decimal(19,4)) AS PerformancePct,
                   CASE WHEN T.Compared = 10 THEN CAST(T.Recent5Saving - T.Prior5Saving AS decimal(19,4)) END
                       AS ChangeInSavingPerMtr,
                   CASE WHEN P.RankGroup = 'Lower' THEN 2 WHEN P.RankGroup IS NOT NULL THEN 1 ELSE 3 END AS SortGroup,
                   CASE WHEN P.RankGroup IS NOT NULL THEN P.RankGroup
                        WHEN P.PerformancePct IS NULL THEN 'Insufficient data' ELSE 'Other' END AS RankGroup,
                   CASE WHEN P.RankGroup IS NOT NULL THEN P.GroupRank END AS GroupRank
            INTO #Fab10Styles
            FROM Totals AS T
            LEFT JOIN Picks AS P ON P.FABCODE = T.FABCODE
            LEFT JOIN StyleNames AS N ON N.FABCODE = T.FABCODE
            WHERE @ShowAllStyles = 1 OR P.RankGroup IS NOT NULL;

            -- 1. Positive = post-cost below pre-cost. Negative = cost overrun.
            -- ChangeInSavingPerMtr is the latest five minus the prior five, for reference only.
            SELECT RankGroup, GroupRank, FABCODE AS FabricCode, STYLE_NAME AS StyleName,
                   OrdersFound, Compared AS TotalOrders, Unpaired, AvgPreCostPerMtr, AvgPostCostPerMtr,
                   AvgSavingPerMtr, PerformancePct AS CostSavingPercentage,
                   BelowPreCost AS BetterPerformingOrders, AbovePreCost AS UnderperformingOrders,
                   AtPreCost, ChangeInSavingPerMtr
            FROM #Fab10Styles
            ORDER BY SortGroup, GroupRank, FABCODE;

            -- 2. Up to ten completed cost comparisons per displayed style, newest first.
            SELECT S.RankGroup, S.GroupRank, O.FABCODE AS FabricCode, S.STYLE_NAME, O.OrderNo AS RecencyRank,
                   ISNULL(O.SO_NO, '') AS SoNo, O.PIID, O.PINO, O.PIDATE, O.TRNSID AS TransactionId,
                   O.CSID AS CostId, O.PCOSTID AS PostCostId, O.COST_PER_MTR AS PreCostPerMtr,
                   O.POST_COST_PER_MTR AS PostCostPerMtr, O.SavingPerMtr AS CostSavingPerMtr,
                   CAST(O.SavingPerMtr * 100.0 / NULLIF(O.COST_PER_MTR, 0) AS decimal(19,4)) AS CostSavingPercentage,
                   CASE WHEN O.SavingPerMtr > 0 THEN 'Below pre-cost'
                        WHEN O.SavingPerMtr < 0 THEN 'Above pre-cost' ELSE 'At pre-cost' END AS PerformanceStatus
            FROM #Fab10Styles AS S
            JOIN #Fab10Orders AS O ON O.FABCODE = S.FABCODE
            ORDER BY S.SortGroup, S.GroupRank, S.FABCODE, O.OrderNo;

            DROP TABLE #Fab10Orders, #Fab10Styles;";
    }
}
