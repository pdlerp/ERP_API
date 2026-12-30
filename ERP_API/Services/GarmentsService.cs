using ERP_API.Interfaces;
using ERP_API.Models;

namespace ERP_API.Services
{
    public class GarmentsService : IGarmentsService
    {
        private readonly DapperContext<GarmentsSummary> _context;

        public GarmentsService(DapperContext<GarmentsSummary> context)
        {
            _context = context;
        }

        public async Task<GarmentsSummary?> GetSummaryCard()
        {
            string query = $@"
                SET NOCOUNT ON;

                DECLARE @Today date = CAST(GETDATE() AS date);
                DECLARE @Yesterday date = DATEADD(day,-1,@Today),
                        @Tomorrow date = DATEADD(day,1,@Today),
                        @MonthStart date = DATEFROMPARTS(YEAR(@Today),MONTH(@Today),1);
                DECLARE @FromDate date = CASE WHEN @Yesterday < @MonthStart THEN @Yesterday ELSE @MonthStart END;

                DECLARE @CuttingProductionYesterday bigint, @CuttingProductionCurrentMonth bigint,
                        @SewingProductionYesterday bigint, @SewingProductionCurrentMonth bigint,
                        @WashYesterday bigint, @WashCurrentMonth bigint,
                        @FinishingPackingYesterday bigint, @FinishingPackingCurrentMonth bigint,
                        @GarmentsDeliveryYesterday bigint, @GarmentsDeliveryCurrentMonth bigint;

                SELECT
                    @CuttingProductionYesterday = SUM(CASE WHEN B.ProductionDate >= @Yesterday AND B.ProductionDate < @Today
                        THEN CAST(ISNULL(C.ProductionQty,0) AS bigint) ELSE 0 END),
                    @CuttingProductionCurrentMonth = SUM(CASE WHEN B.ProductionDate >= @MonthStart
                        THEN CAST(ISNULL(C.ProductionQty,0) AS bigint) ELSE 0 END)
                FROM {DBSource.PDLGMT}.dbo.cut_ProductionMaster B
                INNER JOIN {DBSource.PDLGMT}.dbo.cut_ProductionChild C ON B.ProductionMasterID = C.ProductionMasterID AND C.IsDeleted = 0
                WHERE B.Approved = 1
                  AND B.ProductionDate >= @FromDate AND B.ProductionDate < @Tomorrow;

                SELECT
                    @SewingProductionYesterday = SUM(CASE WHEN B.ProductionDate >= @Yesterday AND B.ProductionDate < @Today
                        THEN CAST(ISNULL(C.ProductionQty,0) AS bigint) ELSE 0 END),
                    @SewingProductionCurrentMonth = SUM(CASE WHEN B.ProductionDate >= @MonthStart
                        THEN CAST(ISNULL(C.ProductionQty,0) AS bigint) ELSE 0 END)
                FROM {DBSource.PDLGMT}.dbo.sew_ProductionMaster B
                INNER JOIN {DBSource.PDLGMT}.dbo.sew_ProductionChild C ON B.ProductionMasterID = C.ProductionMasterID AND C.IsDeleted = 0
                WHERE B.Approved = 1
                  AND B.ProductionDate >= @FromDate AND B.ProductionDate < @Tomorrow;

                SELECT
                    @WashYesterday = SUM(CASE WHEN B.ReceiveDate >= @Yesterday AND B.ReceiveDate < @Today
                        THEN CAST(ISNULL(C.ReceiveQty,0) AS bigint) ELSE 0 END),
                    @WashCurrentMonth = SUM(CASE WHEN B.ReceiveDate >= @MonthStart
                        THEN CAST(ISNULL(C.ReceiveQty,0) AS bigint) ELSE 0 END)
                FROM {DBSource.PDLGMT}.dbo.log_EMBL_ReceiveMaster B
                INNER JOIN {DBSource.PDLGMT}.dbo.log_EMBL_ReceiveChild C ON B.ReceiveMasterID = C.ReceiveMasterID AND C.IsDeleted = 0
                WHERE B.Approved = 1
                  AND B.ReceiveDate >= @FromDate AND B.ReceiveDate < @Tomorrow;

                SELECT
                    @FinishingPackingYesterday = SUM(CASE WHEN B.CartonDate >= @Yesterday AND B.CartonDate < @Today
                        THEN CAST(ISNULL(C.PackQty,0) AS bigint) ELSE 0 END),
                    @FinishingPackingCurrentMonth = SUM(CASE WHEN B.CartonDate >= @MonthStart
                        THEN CAST(ISNULL(C.PackQty,0) AS bigint) ELSE 0 END)
                FROM {DBSource.PDLGMT}.dbo.fin_CartonMaster B
                INNER JOIN {DBSource.PDLGMT}.dbo.fin_CartonChild C ON B.CartonMasterID = C.CartonMasterID AND C.IsDeleted = 0
                WHERE B.Approved = 1
                  AND B.CartonDate >= @FromDate AND B.CartonDate < @Tomorrow;

                SELECT
                    @GarmentsDeliveryYesterday = SUM(CASE WHEN B.ChallanDate >= @Yesterday AND B.ChallanDate < @Today
                        THEN CAST(ISNULL(C.PcsQty,0) AS bigint) - ISNULL(R.ReturnPcsQty,0) ELSE 0 END),
                    @GarmentsDeliveryCurrentMonth = SUM(CASE WHEN B.ChallanDate >= @MonthStart
                        THEN CAST(ISNULL(C.PcsQty,0) AS bigint) - ISNULL(R.ReturnPcsQty,0) ELSE 0 END)
                FROM {DBSource.PDLGMT}.dbo.inv_GMT_ShipmentMaster B
                INNER JOIN {DBSource.PDLGMT}.dbo.inv_GMT_ShipmentChild C ON B.ShipmentMasterID = C.ShipmentMasterID AND C.IsDeleted = 0
                LEFT JOIN (
                    SELECT ShipmentChildID, SUM(CAST(ISNULL(ReturnPcsQty,0) AS bigint)) AS ReturnPcsQty
                    FROM {DBSource.PDLGMT}.dbo.inv_GMT_ShipmentReturnChild
                    WHERE IsDeleted = 0
                    GROUP BY ShipmentChildID
                ) R ON C.ShipmentChildID = R.ShipmentChildID
                WHERE B.Approved = 1 AND ISNULL(B.IsChallanCancel,0) = 0
                  AND B.ChallanDate >= @FromDate AND B.ChallanDate < @Tomorrow;

                SELECT
                    ISNULL(@CuttingProductionYesterday,0) AS CuttingProductionYesterday,
                    ISNULL(@CuttingProductionCurrentMonth,0) AS CuttingProductionCurrentMonth,
                    ISNULL(@SewingProductionYesterday,0) AS SewingProductionYesterday,
                    ISNULL(@SewingProductionCurrentMonth,0) AS SewingProductionCurrentMonth,
                    ISNULL(@WashYesterday,0) AS WashYesterday,
                    ISNULL(@WashCurrentMonth,0) AS WashCurrentMonth,
                    ISNULL(@FinishingPackingYesterday,0) AS FinishingPackingYesterday,
                    ISNULL(@FinishingPackingCurrentMonth,0) AS FinishingPackingCurrentMonth,
                    ISNULL(@GarmentsDeliveryYesterday,0) AS GarmentsDeliveryYesterday,
                    ISNULL(@GarmentsDeliveryCurrentMonth,0) AS GarmentsDeliveryCurrentMonth;";

            return await _context.GetSingleDataAsync<GarmentsSummary>(query);
        }

        public async Task<List<GarmentsRanking>> GetTopTenBrands()
        {
            string query = $@"
                DECLARE @Today date = CAST(GETDATE() AS date);

                SELECT TOP 10 ISNULL(A.BrandName,'') AS Name,
                       SUM(CAST(ISNULL(A.ColorWisePoQty,0) AS bigint)) AS TotalQty
                FROM {DBSource.PDLGMT}.dbo.vw_POInfoColorDetails A
                WHERE A.POCreatedDate >= DATEADD(day,-30,@Today) AND A.POCreatedDate < DATEADD(day,1,@Today)
                  AND A.Approved = 1
                GROUP BY A.BrandName
                ORDER BY TotalQty DESC, A.BrandName;";

            return await _context.GetDataAsync<GarmentsRanking>(query);
        }

        public async Task<List<GarmentsRanking>> GetTopTenStyles()
        {
            string query = $@"
                DECLARE @Today date = CAST(GETDATE() AS date);

                SELECT TOP 10 ISNULL(A.StyleNo,'') AS Name,
                       SUM(CAST(ISNULL(A.ColorWisePoQty,0) AS bigint)) AS TotalQty
                FROM {DBSource.PDLGMT}.dbo.vw_POInfoColorDetails A
                WHERE A.POCreatedDate >= DATEADD(day,-30,@Today) AND A.POCreatedDate < DATEADD(day,1,@Today)
                  AND A.Approved = 1
                GROUP BY A.StyleNo
                ORDER BY TotalQty DESC, A.StyleNo;";

            return await _context.GetDataAsync<GarmentsRanking>(query);
        }

        public async Task<List<GarmentsOrder>> GetCurrentMonthOrder()
        {
            string query = $@"
                DECLARE @Today date = CAST(GETDATE() AS date);

                SELECT ISNULL(NULLIF(LTRIM(RTRIM(tm.TeamName)),''),'Unassigned') AS TeamName,
                       DATENAME(month,D.ShipmentDate) AS MonthName,
                       SUM(CAST(ISNULL(D.POQty,0) AS bigint)) AS OrderQty,
                       CAST(ROUND(SUM(CASE WHEN cost.CurrencyID = 2
                            THEN ISNULL(D.POQty,0) * ISNULL(cost.FinalFOB,0) ELSE 0 END),2) AS decimal(18,2)) AS TotalValueUSD
                FROM {DBSource.PDLGMT}.dbo.mkt_POMaster A
                INNER JOIN {DBSource.PDLGMT}.dbo.mkt_POColor B ON A.POMasterID = B.POMasterID AND B.IsDeleted = 0
                INNER JOIN {DBSource.PDLGMT}.dbo.mkt_StyleChild C ON B.StyleID = C.StyleID
                INNER JOIN {DBSource.PDLGMT}.dbo.mkt_POChild D ON B.POColorID = D.POColorID AND D.IsDeleted = 0
                LEFT JOIN {DBSource.PDLGMT}.dbo.bas_PDLMerchandiserInfo mtp ON C.MerchandiserID = mtp.MerchandiserID
                LEFT JOIN {DBSource.PDLHRM}.dbo.emp_EmploymentInfo emp ON mtp.EmployeeID = emp.EmployeeID
                LEFT JOIN {DBSource.PDLGMT}.dbo.bas_Team tm ON C.TeamID = tm.TeamID
                LEFT JOIN {DBSource.PDLGMT}.dbo.cos_PreCostingMaster cost ON B.PreCostingMasterID = cost.PreCostingMasterID
                WHERE ISNULL(A.Reject,0) = 0
                  AND D.ShipmentDate >= DATEFROMPARTS(YEAR(@Today),MONTH(@Today),1)
                  AND D.ShipmentDate < DATEADD(day,1,EOMONTH(@Today))
                GROUP BY tm.TeamName, DATENAME(month,D.ShipmentDate)
                ORDER BY tm.TeamName;";

            return await _context.GetDataAsync<GarmentsOrder>(query);
        }

        public async Task<List<GarmentsProduction>> GetSewProduction()
        {
            string query = $@"
                DECLARE @Today date = CAST(GETDATE() AS date);

                SELECT A.ProductionDate, SUM(CAST(ISNULL(B.ProductionQty,0) AS bigint)) AS TotalQty
                FROM {DBSource.PDLGMT}.dbo.sew_ProductionMaster A
                INNER JOIN {DBSource.PDLGMT}.dbo.sew_ProductionChild B ON A.ProductionMasterID = B.ProductionMasterID AND B.IsDeleted = 0
                INNER JOIN {DBSource.PDLGMT}.dbo.vw_POInfoSizeDetails C ON B.POChildSummaryID = C.POChildSummaryID
                WHERE A.ProductionDate >= DATEADD(day,-30,@Today) AND A.ProductionDate < DATEADD(day,1,@Today)
                  AND A.Approved = 1
                GROUP BY A.ProductionDate
                ORDER BY A.ProductionDate;";

            return await _context.GetDataAsync<GarmentsProduction>(query);
        }

        public async Task<List<GarmentsLine>> GetSewingHourlyProductionAndDHU(DateTime productionDate)
        {
            string query = $@"
                ;WITH DefectData AS
                (
                    SELECT HourlyProductionChildID, SUM(CAST(ISNULL(DefectQty, 0) AS bigint)) DefectQty,
                        SUM(CASE WHEN HourNo = 1 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H01DefectQty,
                        SUM(CASE WHEN HourNo = 2 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H02DefectQty,
                        SUM(CASE WHEN HourNo = 3 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H03DefectQty,
                        SUM(CASE WHEN HourNo = 4 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H04DefectQty,
                        SUM(CASE WHEN HourNo = 5 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H05DefectQty,
                        SUM(CASE WHEN HourNo = 6 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H06DefectQty,
                        SUM(CASE WHEN HourNo = 7 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H07DefectQty,
                        SUM(CASE WHEN HourNo = 8 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H08DefectQty,
                        SUM(CASE WHEN HourNo = 9 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H09DefectQty,
                        SUM(CASE WHEN HourNo = 10 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H10DefectQty,
                        SUM(CASE WHEN HourNo = 11 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H11DefectQty,
                        SUM(CASE WHEN HourNo = 12 THEN CAST(ISNULL(DefectQty, 0) AS bigint) ELSE 0 END) H12DefectQty
                    FROM {DBSource.PDLGMT}.dbo.sew_HourlyDefectChild
                    WHERE ISNULL(IsDeleted, 0) = 0
                    GROUP BY HourlyProductionChildID
                ),
                HourData AS
                (
                    SELECT D.LineID, D.LineNumber,
                        SUM(CAST(ISNULL(B.TargetQty, 0) AS bigint)) TargetQty,
                        MAX(B.TargetWorkingHour) TargetWorkingHour,
                        SUM(CAST(ISNULL(B.H01Qty, 0) AS bigint)) H01Qty,
                        SUM(CAST(ISNULL(B.H02Qty, 0) AS bigint)) H02Qty,
                        SUM(CAST(ISNULL(B.H03Qty, 0) AS bigint)) H03Qty,
                        SUM(CAST(ISNULL(B.H04Qty, 0) AS bigint)) H04Qty,
                        SUM(CAST(ISNULL(B.H05Qty, 0) AS bigint)) H05Qty,
                        SUM(CAST(ISNULL(B.H06Qty, 0) AS bigint)) H06Qty,
                        SUM(CAST(ISNULL(B.H07Qty, 0) AS bigint)) H07Qty,
                        SUM(CAST(ISNULL(B.H08Qty, 0) AS bigint)) H08Qty,
                        SUM(CAST(ISNULL(B.H09Qty, 0) AS bigint)) H09Qty,
                        SUM(CAST(ISNULL(B.H10Qty, 0) AS bigint)) H10Qty,
                        SUM(CAST(ISNULL(B.H11Qty, 0) AS bigint)) H11Qty,
                        SUM(CAST(ISNULL(B.H12Qty, 0) AS bigint)) H12Qty,
                        SUM(CAST(ISNULL(C.H01DefectQty, 0) AS bigint)) H01DefectQty,
                        SUM(CAST(ISNULL(C.H02DefectQty, 0) AS bigint)) H02DefectQty,
                        SUM(CAST(ISNULL(C.H03DefectQty, 0) AS bigint)) H03DefectQty,
                        SUM(CAST(ISNULL(C.H04DefectQty, 0) AS bigint)) H04DefectQty,
                        SUM(CAST(ISNULL(C.H05DefectQty, 0) AS bigint)) H05DefectQty,
                        SUM(CAST(ISNULL(C.H06DefectQty, 0) AS bigint)) H06DefectQty,
                        SUM(CAST(ISNULL(C.H07DefectQty, 0) AS bigint)) H07DefectQty,
                        SUM(CAST(ISNULL(C.H08DefectQty, 0) AS bigint)) H08DefectQty,
                        SUM(CAST(ISNULL(C.H09DefectQty, 0) AS bigint)) H09DefectQty,
                        SUM(CAST(ISNULL(C.H10DefectQty, 0) AS bigint)) H10DefectQty,
                        SUM(CAST(ISNULL(C.H11DefectQty, 0) AS bigint)) H11DefectQty,
                        SUM(CAST(ISNULL(C.H12DefectQty, 0) AS bigint)) H12DefectQty,
                        SUM(CAST(ISNULL(C.DefectQty, 0) AS bigint)) DefectQty
                    FROM {DBSource.PDLGMT}.dbo.sew_HourlyProductionMaster A
                    INNER JOIN {DBSource.PDLGMT}.dbo.sew_HourlyProductionChild B ON A.HourlyProductionMasterID = B.HourlyProductionMasterID AND B.IsDeleted = 0
                    INNER JOIN {DBSource.PDLGMT}.dbo.ie_LineStyleChild LS ON B.LineStyleChildID = LS.LineStyleChildID
                    INNER JOIN {DBSource.PDLGMT}.dbo.bas_Line D ON LS.LineID = D.LineID
                    LEFT JOIN DefectData C ON B.HourlyProductionChildID = C.HourlyProductionChildID
                    WHERE A.ProductionDate >= @ProductionDate
                      AND A.ProductionDate < DATEADD(DAY, 1, @ProductionDate)
                    GROUP BY D.LineID, D.LineNumber
                ),
                LineData AS
                (
                    SELECT H.*,
                        H01Qty + H02Qty + H03Qty + H04Qty + H05Qty + H06Qty +
                        H07Qty + H08Qty + H09Qty + H10Qty + H11Qty + H12Qty AS ProductionQty
                    FROM HourData H
                ),
                ChartData AS
                (
                    SELECT L.*,
                        DHU = CAST(ISNULL(DefectQty * 100.0 / NULLIF(ProductionQty, 0), 0) AS DECIMAL(18,2)),
                        Efficiency = CAST(ProductionQty * 100.0 / NULLIF(TargetQty, 0) AS DECIMAL(18,2)),
                        OverallTargetQty = SUM(CAST(TargetQty AS BIGINT)) OVER(),
                        OverallProductionQty = SUM(CAST(ProductionQty AS BIGINT)) OVER(),
                        OverallDefectQty = SUM(CAST(DefectQty AS BIGINT)) OVER()
                    FROM LineData L
                )
                SELECT LineID, LineNumber, TargetQty, ProductionQty, DefectQty, DHU, Efficiency,
                    HourlyTargetQty = CASE WHEN TargetWorkingHour > 0
                        THEN CAST(ROUND(TargetQty * 1.0 / NULLIF(TargetWorkingHour, 0), 0) AS bigint) END,
                    OverallTargetQty, OverallProductionQty,
                    H01Qty, H02Qty, H03Qty, H04Qty, H05Qty, H06Qty,
                    H07Qty, H08Qty, H09Qty, H10Qty, H11Qty, H12Qty,
                    H01DefectQty, H02DefectQty, H03DefectQty, H04DefectQty,
                    H05DefectQty, H06DefectQty, H07DefectQty, H08DefectQty,
                    H09DefectQty, H10DefectQty, H11DefectQty, H12DefectQty,
                    OverallEfficiency = CAST(OverallProductionQty * 100.0 / NULLIF(OverallTargetQty, 0) AS DECIMAL(18,2)),
                    OverallDHU = CAST(OverallDefectQty * 100.0 / NULLIF(OverallProductionQty, 0) AS DECIMAL(18,2)),
                    LineChartLabel = CONCAT(LineNumber, CHAR(10), 'E: ', ISNULL(CONVERT(VARCHAR(30), Efficiency) + '%', 'N/A'),
                        CHAR(10), 'D: ', CASE WHEN ProductionQty > 0 THEN CONVERT(VARCHAR(30), DHU) + '%' ELSE 'N/A' END)
                FROM ChartData
                ORDER BY LineNumber;";

            return await _context.GetDataAsync<GarmentsLine>(query, new { ProductionDate = productionDate.Date });
        }
    }
}
