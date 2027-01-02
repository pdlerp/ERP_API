using ERP_API.Interfaces;
using ERP_API.Models;

namespace ERP_API.Services
{
    public class DenimFabricService : IDenimFabricService
    {
        private readonly DapperContext<DenimFabricSummary> _context;

        public DenimFabricService(DapperContext<DenimFabricSummary> context)
        {
            _context = context;
        }

        public async Task<DenimFabricSummary?> GetSummary()
        {
            string strQuery = $@"
                SET NOCOUNT ON;

                DECLARE @ReportDate DATE = CAST(GETDATE() AS DATE);

                DECLARE @PreviousDate DATE = DATEADD(DAY, -1, @ReportDate),
                        @NextDate DATE = DATEADD(DAY, 1, @ReportDate),
                        @MonthStart DATE = DATEFROMPARTS(YEAR(@ReportDate), MONTH(@ReportDate), 1),
                        @NextMonthStart DATE = DATEADD(DAY, 1, EOMONTH(@ReportDate));

                DECLARE @InspectionPreviousDay INT,
                        @InspectionTodayDay INT,
                        @FabricStoreReceivePreviousDay INT,
                        @FabricStoreReceiveTodayDay INT,
                        @FabricStoreDeliveryPreviousDay INT,
                        @FabricStoreDeliveryTodayDay INT,
                        @FabricStoreDeliveryMonthly INT,
                        @FabricStockDate DATE,
                        @TotalFabricStockYds DECIMAL(18, 2),
                        @TotalFabricStockRolls INT;

                -- Inspection Production
                SELECT
                    @InspectionPreviousDay = CAST(SUM(CASE WHEN ROLL_INSPDATE < @ReportDate THEN ISNULL(LENGTH_1,0) + ISNULL(LENGTH_2,0) ELSE 0 END) AS INT),
                    @InspectionTodayDay = CAST(SUM(CASE WHEN ROLL_INSPDATE >= @ReportDate THEN ISNULL(LENGTH_1,0) + ISNULL(LENGTH_2,0) ELSE 0 END) AS INT)
                FROM {DBSource.PDLERP}..F_PR_INSPECTION_PROCESS_DETAILS
                WHERE FAB_GRADE = 'A' AND PROCESS_TYPE = 1 AND ROLL_INSPDATE >= @PreviousDate AND ROLL_INSPDATE < @NextDate;

                -- Fabric Store Receive
                SELECT
                    @FabricStoreReceivePreviousDay = CAST(SUM(CASE WHEN A.RCVDATE < @ReportDate THEN ISNULL(ID.LENGTH_1,0) + ISNULL(ID.LENGTH_2,0) ELSE 0 END) AS INT),
                    @FabricStoreReceiveTodayDay = CAST(SUM(CASE WHEN A.RCVDATE >= @ReportDate THEN ISNULL(ID.LENGTH_1,0) + ISNULL(ID.LENGTH_2,0) ELSE 0 END) AS INT)
                FROM {DBSource.PDLERP}..F_FS_FABRIC_RCV_MASTER A
                INNER JOIN {DBSource.PDLERP}..F_FS_FABRIC_RCV_DETAILS B ON A.RCVID = B.RCVID
                INNER JOIN {DBSource.PDLERP}..F_PR_INSPECTION_PROCESS_DETAILS ID ON B.ROLL_ID = ID.ROLL_ID
                WHERE ID.FAB_GRADE = 'A' AND A.RCVDATE >= @PreviousDate AND A.RCVDATE < @NextDate;

                -- Fabric Store Delivery
                SELECT
                    @FabricStoreDeliveryPreviousDay = CAST(SUM(CASE WHEN A.D_CHALLANDATE >= @PreviousDate AND A.D_CHALLANDATE < @ReportDate THEN ISNULL(ID.LENGTH_1,0) + ISNULL(ID.LENGTH_2,0) ELSE 0 END) AS INT),
                    @FabricStoreDeliveryTodayDay = CAST(SUM(CASE WHEN A.D_CHALLANDATE >= @ReportDate AND A.D_CHALLANDATE < @NextDate THEN ISNULL(ID.LENGTH_1,0) + ISNULL(ID.LENGTH_2,0) ELSE 0 END) AS INT),
                    @FabricStoreDeliveryMonthly = CAST(SUM(CASE WHEN A.D_CHALLANDATE >= @MonthStart AND A.D_CHALLANDATE < @NextMonthStart THEN ISNULL(ID.LENGTH_1,0) + ISNULL(ID.LENGTH_2,0) ELSE 0 END) AS INT)
                FROM {DBSource.PDLERP}..F_FS_DELIVERYCHALLAN_PACK_MASTER A
                INNER JOIN {DBSource.PDLERP}..F_FS_DELIVERYCHALLAN_PACK_DETAILS B ON A.D_CHALLANID = B.D_CHALLANID
                INNER JOIN {DBSource.PDLERP}..F_FS_FABRIC_RCV_DETAILS RCV ON B.ROLL_NO = RCV.TRNSID
                INNER JOIN {DBSource.PDLERP}..F_PR_INSPECTION_PROCESS_DETAILS ID ON RCV.ROLL_ID = ID.ROLL_ID
                WHERE A.DELIVERY_TYPE IN (3,4) AND A.DC_NO IS NOT NULL AND ISNULL(A.CHALLAN_CANCEL,0) = 0 AND ID.FAB_GRADE = 'A'
                AND A.D_CHALLANDATE >= CASE WHEN @PreviousDate < @MonthStart THEN @PreviousDate ELSE @MonthStart END
                AND A.D_CHALLANDATE < @NextMonthStart;

                -- Latest saved Fabric Stock Summary balance.
                SELECT TOP (1)
                    @FabricStockDate = TRY_CONVERT(DATE, [Date]),
                    @TotalFabricStockYds = BalLengthYds,
                    @TotalFabricStockRolls = BalTotalRoll
                FROM {DBSource.PDLERP}..FS_FABRIC_DELIVERY_DATE_WISE_HISTORY
                WHERE TRY_CONVERT(DATE, [Date]) <= @ReportDate
                ORDER BY TRY_CONVERT(DATE, [Date]) DESC;

                SELECT
                    ISNULL(@InspectionPreviousDay,0) AS InspectionYesterday,
                    ISNULL(@InspectionTodayDay,0) AS InspectionToday,
                    ISNULL(@FabricStoreReceivePreviousDay,0) AS ReceiveYesterday,
                    ISNULL(@FabricStoreReceiveTodayDay,0) AS ReceiveToday,
                    ISNULL(@FabricStoreDeliveryPreviousDay,0) AS DeliveryYesterday,
                    ISNULL(@FabricStoreDeliveryTodayDay,0) AS DeliveryToday,
                    ISNULL(@FabricStoreDeliveryMonthly,0) AS DeliveryCurrentMonth,
                    @FabricStockDate AS FabricStockDate,
                    @TotalFabricStockYds AS TotalFabricStockYds,
                    @TotalFabricStockRolls AS TotalFabricStockRolls;
            ";

            return await _context.GetSingleDataAsync<DenimFabricSummary>(strQuery);
        }

        public async Task<List<MarketingTeamStatus>> GetMarketingTeamStatus()
        {
            string strQuery = $@"
                SET NOCOUNT ON;

                DECLARE @Now DATETIME = GETDATE();

                ;WITH TeamSummary AS
                (
                    SELECT tm.TEAM_NAME,
                        TOTAL_PI_QTY = CAST(ISNULL(SUM(CASE WHEN u.UNAME = 'MTR'
                            THEN pd.QTY * 1.09361 ELSE pd.QTY END), 0) AS DECIMAL(18,0))
                    FROM {DBSource.PDLERP}..COM_EX_PIMASTER pm
                    INNER JOIN {DBSource.PDLERP}..COM_EX_PI_DETAILS pd ON pm.PIID = pd.PIID AND SO_STATUS = 1
                    INNER JOIN {DBSource.PDLERP}..COM_EX_LCDETAILS ld ON ld.PIID = pd.PIID
                    INNER JOIN {DBSource.PDLERP}..COM_EX_LCINFO li ON li.LCID = ld.LCID
                    LEFT JOIN {DBSource.PDLERP}..COM_EX_FABSTYLE fs ON fs.STYLEID = pd.STYLEID
                    LEFT JOIN {DBSource.PDLERP}..RND_FABRICINFO fi ON fi.FABCODE = fs.FABCODE
                    LEFT JOIN {DBSource.PDLERP}..F_BAS_UNITS u ON u.UID = pd.UNIT
                    LEFT JOIN {DBSource.PDLERP}..MKT_TEAM mkt ON mkt.MKT_TEAMID = pm.TEAM_PERSONID
                    INNER JOIN {DBSource.PDLERP}..BAS_TEAMINFO tm ON tm.TEAMID = mkt.TEAMID
                    WHERE li.LCRCVDATE BETWEEN DATEADD(DAY, -30, @Now) AND @Now
                    GROUP BY tm.TEAM_NAME
                )
                SELECT TEAM_NAME, TOTAL_PI_QTY,
                    PERCENTAGE = CAST(ISNULL(TOTAL_PI_QTY * 100.0 /
                        NULLIF(SUM(TOTAL_PI_QTY) OVER(), 0), 0) AS DECIMAL(9,2))
                FROM TeamSummary
                ORDER BY TOTAL_PI_QTY DESC, TEAM_NAME;
            ";

            return await _context.GetDataAsync<MarketingTeamStatus>(strQuery);
        }

        public async Task<List<DailyDeliveryStatus>> GetLastSevenDaysDelivery()
        {
            string strQuery = $@"
                SET NOCOUNT ON;

                DECLARE @toDate DATE = CAST(GETDATE() AS DATE);
                DECLARE @fromDate DATE = DATEADD(DAY, -6, @toDate);

                ;WITH Dates AS
                (
                    SELECT DATEADD(DAY, v.n, @fromDate) AS Date1
                    FROM (VALUES (0),(1),(2),(3),(4),(5),(6)) v(n)
                ), Delivery AS
                (
                    SELECT CAST(A.D_CHALLANDATE AS DATE) AS Date1,
                           CAST(SUM(ISNULL(D.LENGTH_1,0) + ISNULL(D.LENGTH_2,0)) AS BIGINT) AS DELIVERYQTY
                    FROM {DBSource.PDLERP}..F_FS_DELIVERYCHALLAN_PACK_MASTER A
                    INNER JOIN {DBSource.PDLERP}..F_FS_DELIVERYCHALLAN_PACK_DETAILS B ON A.D_CHALLANID = B.D_CHALLANID
                    INNER JOIN {DBSource.PDLERP}..F_FS_FABRIC_RCV_DETAILS C ON B.ROLL_NO = C.TRNSID
                    INNER JOIN {DBSource.PDLERP}..F_PR_INSPECTION_PROCESS_DETAILS D ON C.ROLL_ID = D.ROLL_ID
                    WHERE A.D_CHALLANDATE >= @fromDate
                        AND A.D_CHALLANDATE < DATEADD(DAY, 1, @toDate)
                        AND A.DELIVERY_TYPE IN (3,4)
                        AND ISNULL(A.CHALLAN_CANCEL,0) = 0
                    GROUP BY CAST(A.D_CHALLANDATE AS DATE)
                )
                SELECT DT.Date1, ISNULL(D.DELIVERYQTY,0) AS DELIVERYQTY
                FROM Dates DT
                LEFT JOIN Delivery D ON DT.Date1 = D.Date1
                ORDER BY DT.Date1;
            ";

            return await _context.GetDataAsync<DailyDeliveryStatus>(strQuery);
        }

        public async Task<List<LCDetailsReport>> GetTop10Brands()
        {
            string strQuery = $@"
                SET NOCOUNT ON;

                DECLARE @Now DATETIME = GETDATE();

                SELECT TOP (10) br.BRANDNAME,
                    TOTAL_PI_QTY = CAST(ISNULL(SUM(CASE WHEN u.UNAME = 'MTR'
                        THEN pd.QTY * 1.09361 ELSE pd.QTY END), 0) AS DECIMAL(18,0))
                FROM {DBSource.PDLERP}..COM_EX_PIMASTER pm
                INNER JOIN {DBSource.PDLERP}..COM_EX_PI_DETAILS pd ON pm.PIID = pd.PIID AND pd.SO_STATUS = 1
                INNER JOIN {DBSource.PDLERP}..COM_EX_LCDETAILS ld ON ld.PIID = pd.PIID
                INNER JOIN {DBSource.PDLERP}..COM_EX_LCINFO li ON li.LCID = ld.LCID
                LEFT JOIN {DBSource.PDLERP}..F_BAS_UNITS u ON u.UID = pd.UNIT
                LEFT JOIN {DBSource.PDLERP}..BAS_BRANDINFO br ON br.BRANDID = pm.BRANDID
                WHERE li.LCRCVDATE BETWEEN DATEADD(DAY, -30, @Now) AND @Now
                GROUP BY br.BRANDNAME
                ORDER BY TOTAL_PI_QTY DESC, br.BRANDNAME;
            ";

            return await _context.GetDataAsync<LCDetailsReport>(strQuery);
        }

        public async Task<List<LCDetailsReport>> GetTop10Buyers()
        {
            string strQuery = $@"
                SET NOCOUNT ON;

                DECLARE @Now DATETIME = GETDATE();

                SELECT TOP (10) bu.BUYER_NAME,
                    TOTAL_PI_QTY = CAST(ISNULL(SUM(CASE WHEN u.UNAME = 'MTR'
                        THEN pd.QTY * 1.09361 ELSE pd.QTY END), 0) AS DECIMAL(18,0))
                FROM {DBSource.PDLERP}..COM_EX_PIMASTER pm
                INNER JOIN {DBSource.PDLERP}..COM_EX_PI_DETAILS pd ON pm.PIID = pd.PIID AND pd.SO_STATUS = 1
                INNER JOIN {DBSource.PDLERP}..COM_EX_LCDETAILS ld ON ld.PIID = pd.PIID
                INNER JOIN {DBSource.PDLERP}..COM_EX_LCINFO li ON li.LCID = ld.LCID
                LEFT JOIN {DBSource.PDLERP}..F_BAS_UNITS u ON u.UID = pd.UNIT
                LEFT JOIN {DBSource.PDLERP}..BAS_BUYERINFO bu ON bu.BUYERID = pm.BUYERID
                WHERE li.LCRCVDATE BETWEEN DATEADD(DAY, -30, @Now) AND @Now
                GROUP BY bu.BUYER_NAME
                ORDER BY TOTAL_PI_QTY DESC, bu.BUYER_NAME;
            ";

            return await _context.GetDataAsync<LCDetailsReport>(strQuery);
        }

        public async Task<ProductionOverview?> GetProductionOverview(DateTime entryDate)
        {
            string strQuery = $@"
                SET NOCOUNT ON;

                DECLARE @RopeWarpingLength INT,
                        @DirectWarpingLength INT,
                        @EkruWarpingLength INT,
                        @SectionalWarpingLength INT,
                        @MorissonDyeingLength INT,
                        @SmartTechDyeingLength INT,
                        @SlasherDyeingLength INT,
                        @LCBProcessLength INT,
                        @SizingLenghPerBeam INT,
                        @AirjetDoffLength INT,
                        @RappierDoffLength INT,
                        @FinLength INT,
                        @Length_YDS INT;

                SELECT @RopeWarpingLength = ROUND(SUM(ISNULL(B.WarpingLengthChild, 0)) * 1.0936, 0)
                FROM {DBSource.PDLERP}..War_WarpingProcessRope_DP_Master A
                INNER JOIN {DBSource.PDLERP}..War_WarpingProcessRope_DP_Child B
                    ON A.WarpingRopeMasterID = B.WarpingRopeMasterID AND ISNULL(B.IsDeleted, 0) = 0
                WHERE CAST(B.ProductionChildDate AS DATE) = @EntryDate;

                SELECT @DirectWarpingLength = SUM(CASE WHEN A.WarpingTypeID = 2005 THEN ISNULL(B.WarpingLengthChild, 0) ELSE 0 END),
                       @EkruWarpingLength = SUM(CASE WHEN A.WarpingTypeID = 2004 THEN ISNULL(B.WarpingLengthChild, 0) ELSE 0 END),
                       @SectionalWarpingLength = ROUND(SUM(CASE WHEN A.WarpingTypeID = 2006
                           THEN ISNULL(B.WarpingLengthChild, 0) ELSE 0 END) * 1.0936, 0)
                FROM {DBSource.PDLERP}..War_WarpingProcess_DP_Master A
                INNER JOIN {DBSource.PDLERP}..War_WarpingProcess_DP_Child B
                    ON A.WarpingMasterID = B.WarpingMasterID AND ISNULL(B.IsDeleted, 0) = 0
                WHERE CAST(B.ProductionChildDate AS DATE) = @EntryDate AND A.WarpingTypeID IN (2004, 2005, 2006);

                SELECT @MorissonDyeingLength = ROUND(SUM(CASE WHEN B.RopeMachineID = 1
                           THEN ISNULL(B.DyeingLengthChild, 0) ELSE 0 END) * 1.0936, 0),
                       @SmartTechDyeingLength = ROUND(SUM(CASE WHEN B.RopeMachineID IN (2, 3)
                           THEN ISNULL(B.DyeingLengthChild, 0) ELSE 0 END) * 1.0936, 0)
                FROM {DBSource.PDLERP}..DYE_ProcessRope_DP_Master A
                INNER JOIN {DBSource.PDLERP}..DYE_ProcessRope_DP_Child B
                    ON A.DyeingProcessRopeMasterID = B.DyeingProcessRopeMasterID AND ISNULL(B.IsDeleted, 0) = 0
                WHERE CAST(B.ProductionChildDate AS DATE) = @EntryDate AND B.RopeMachineID IN (1, 2, 3);

                SELECT @SlasherDyeingLength = ROUND(SUM(ISNULL(B.DyeingLengthChild, 0)) * 1.0936, 0)
                FROM {DBSource.PDLERP}..DYE_SlasherDyeing_DP_Master A
                INNER JOIN {DBSource.PDLERP}..DYE_SlasherDyeing_DP_Child B
                    ON A.SlasherDyeingMasterID = B.SlasherDyeingMasterID AND ISNULL(B.IsDeleted, 0) = 0
                WHERE CAST(B.ProductionChildDate AS DATE) = @EntryDate;

                SELECT @LCBProcessLength = ROUND(SUM(ISNULL(C.BeamLength, 0)) * 1.0936, 0)
                FROM {DBSource.PDLERP}..LCB_ProductionRopeMaster A
                INNER JOIN {DBSource.PDLERP}..PL_PRODUCTION_PLAN_DETAILS B ON A.SubGroupID = B.SUBGROUPID
                INNER JOIN
                (
                    SELECT C.LCBProductionRopeMasterID, MIN(ISNULL(D.BeamLength, 0)) AS BeamLength
                    FROM {DBSource.PDLERP}..LCB_ProductionRopeChilds C
                    INNER JOIN {DBSource.PDLERP}..LCB_ProductionRopeProcessChilds D
                        ON C.LCBProductionRopeChildsID = D.LCBProductionRopeChildsID
                    WHERE ISNULL(C.IsDeleted, 0) = 0 AND ISNULL(D.IsDeleted, 0) = 0
                    GROUP BY C.LCBProductionRopeMasterID
                ) C ON A.LCBProductionRopeMasterID = C.LCBProductionRopeMasterID
                WHERE CAST(A.TransactionDate AS DATE) = @EntryDate;

                SELECT @SizingLenghPerBeam = ROUND(SUM(ISNULL(B.LenghPerBeam, 0)) * 1.0936, 0)
                FROM {DBSource.PDLERP}..SIZ_ProcessRopeMaster A
                INNER JOIN {DBSource.PDLERP}..SIZ_ProcessRopeChilds B
                    ON A.SizingProcessMasterID = B.SizingProcessMasterID AND ISNULL(B.IsDeleted, 0) = 0
                WHERE CAST(B.ProductionChildDate AS DATE) = @EntryDate;

                SELECT @AirjetDoffLength = ROUND(SUM(CASE WHEN B.LOOM_TYPE_NAME IN ('Airjet(190)', 'Airjet(230)')
                           THEN ISNULL(A.TOTAL_PROD, 0) ELSE 0 END) * 1.0936, 0),
                       @RappierDoffLength = ROUND(SUM(CASE WHEN B.LOOM_TYPE_NAME = 'Rapier(220)'
                           THEN ISNULL(A.TOTAL_PROD, 0) ELSE 0 END) * 1.0936, 0)
                FROM {DBSource.PDLERP}..F_PR_WEAVING_PRODUCTION A
                INNER JOIN {DBSource.PDLERP}..LOOM_TYPE B ON A.LOOMID = B.LOOMID
                WHERE CAST(A.OPT2 AS DATE) = @EntryDate AND ISNULL(A.IsDeleted, 0) = 0
                    AND B.LOOM_TYPE_NAME IN ('Airjet(190)', 'Airjet(230)', 'Rapier(220)');

                SELECT @FinLength = ROUND(SUM(ISNULL(B.LengthOutput, 0)) * 1.0936, 0)
                FROM {DBSource.PDLERP}..FIN_FinishingProcessMaster A
                INNER JOIN {DBSource.PDLERP}..FIN_FinishingProcessChilds B
                    ON A.FinishingProcessMasterID = B.FinishingProcessMasterID AND ISNULL(B.DELETED, 0) = 0
                   AND B.FinishTypeID = 17
                WHERE CAST(B.ProcessDateChilds AS DATE) = @EntryDate;

                SELECT @Length_YDS = SUM(ISNULL(ID.LENGTH_1, 0) + ISNULL(ID.LENGTH_2, 0) + ISNULL(ID.CUTPCS_YDS, 0))
                FROM {DBSource.PDLERP}.dbo.F_PR_INSPECTION_PROCESS_MASTER IM
                INNER JOIN {DBSource.PDLERP}.dbo.F_PR_INSPECTION_PROCESS_DETAILS ID ON IM.INSPID = ID.INSPID
                WHERE CAST(ID.ROLL_INSPDATE AS DATE) = @EntryDate
                    AND ID.PROCESS_TYPE IN (1, 11, 13) AND ID.FAB_GRADE IN ('A', 'A2', 'A4');

                SELECT CAST(@EntryDate AS DATE) AS EntryDate,
                       ISNULL(@RopeWarpingLength, 0) AS RopeWarpingLength,
                       ROUND((ISNULL(@DirectWarpingLength, 0) + ISNULL(@EkruWarpingLength, 0)) * 1.0936, 0) AS DirectEkruWarpingLength,
                       ISNULL(@SectionalWarpingLength, 0) AS SectionalWarpingLength,
                       ISNULL(@MorissonDyeingLength, 0) AS MorissonDyeingLength,
                       ISNULL(@SmartTechDyeingLength, 0) AS SmartTechDyeingLength,
                       ISNULL(@SlasherDyeingLength, 0) AS SlasherDyeingLength,
                       ISNULL(@LCBProcessLength, 0) AS LCBProcessLength,
                       ISNULL(@SizingLenghPerBeam, 0) AS SizingLenghPerBeam,
                       ISNULL(@AirjetDoffLength, 0) AS AirjetDoffLength,
                       ISNULL(@RappierDoffLength, 0) AS RappierDoffLength,
                       ISNULL(@FinLength, 0) AS FinLength,
                       ISNULL(@Length_YDS, 0) AS Length_YDS;
            ";

            return await _context.GetSingleDataAsync<ProductionOverview>(strQuery, new { EntryDate = entryDate.Date });
        }

        public async Task<List<ProductionTrendPoint>> GetProductionTrend(DateTime entryDate)
        {
            string strQuery = $@"
                SET NOCOUNT ON;

                DECLARE @FirstMonth DATE = DATEADD(MONTH, -5, DATEFROMPARTS(YEAR(@EntryDate), MONTH(@EntryDate), 1));
                DECLARE @EndExclusive DATE = DATEADD(DAY, 1, @EntryDate);

                ;WITH Months AS
                (
                    SELECT DATEADD(MONTH, m.OffsetValue, @FirstMonth) AS MonthStart
                    FROM (VALUES (0), (1), (2), (3), (4), (5)) m(OffsetValue)
                ),
                LCBBeamLengths AS
                (
                    SELECT A.SubGroupID, CAST(A.TransactionDate AS DATE) AS ProductionDate,
                           MIN(ISNULL(D.BeamLength, 0)) AS BeamLength
                    FROM {DBSource.PDLERP}..LCB_ProductionRopeMaster A
                    INNER JOIN {DBSource.PDLERP}..LCB_ProductionRopeChilds C
                        ON A.LCBProductionRopeMasterID = C.LCBProductionRopeMasterID
                    INNER JOIN {DBSource.PDLERP}..LCB_ProductionRopeProcessChilds D
                        ON C.LCBProductionRopeChildsID = D.LCBProductionRopeChildsID
                    WHERE A.TransactionDate >= @FirstMonth AND A.TransactionDate < @EndExclusive
                        AND ISNULL(C.IsDeleted, 0) = 0 AND ISNULL(D.IsDeleted, 0) = 0
                    GROUP BY A.LCBProductionRopeMasterID, A.SubGroupID, CAST(A.TransactionDate AS DATE)
                ),
                DailyStageProduction AS
                (
                    SELECT CAST(B.ProductionChildDate AS DATE) AS ProductionDate, 'Warping' AS StageName,
                           CAST(ROUND(SUM(ISNULL(B.WarpingLengthChild, 0)) * 1.0936, 0) AS BIGINT) AS Quantity
                    FROM {DBSource.PDLERP}..War_WarpingProcessRope_DP_Master A
                    INNER JOIN {DBSource.PDLERP}..War_WarpingProcessRope_DP_Child B
                        ON A.WarpingRopeMasterID = B.WarpingRopeMasterID AND ISNULL(B.IsDeleted, 0) = 0
                    WHERE B.ProductionChildDate >= @FirstMonth AND B.ProductionChildDate < @EndExclusive
                    GROUP BY CAST(B.ProductionChildDate AS DATE)

                    UNION ALL

                    SELECT CAST(B.ProductionChildDate AS DATE), 'Warping',
                           CAST(ROUND((CAST(SUM(CASE WHEN A.WarpingTypeID = 2005 THEN ISNULL(B.WarpingLengthChild, 0) ELSE 0 END) AS BIGINT)
                                     + CAST(SUM(CASE WHEN A.WarpingTypeID = 2004 THEN ISNULL(B.WarpingLengthChild, 0) ELSE 0 END) AS BIGINT))
                                     * 1.0936, 0) AS BIGINT)
                           + CAST(ROUND(SUM(CASE WHEN A.WarpingTypeID = 2006 THEN ISNULL(B.WarpingLengthChild, 0) ELSE 0 END)
                                     * 1.0936, 0) AS BIGINT)
                    FROM {DBSource.PDLERP}..War_WarpingProcess_DP_Master A
                    INNER JOIN {DBSource.PDLERP}..War_WarpingProcess_DP_Child B
                        ON A.WarpingMasterID = B.WarpingMasterID AND ISNULL(B.IsDeleted, 0) = 0
                    WHERE B.ProductionChildDate >= @FirstMonth AND B.ProductionChildDate < @EndExclusive
                        AND A.WarpingTypeID IN (2004, 2005, 2006)
                    GROUP BY CAST(B.ProductionChildDate AS DATE)

                    UNION ALL

                    SELECT CAST(B.ProductionChildDate AS DATE), 'Dyeing',
                           CAST(ROUND(SUM(ISNULL(B.DyeingLengthChild, 0)) * 1.0936, 0) AS BIGINT)
                    FROM {DBSource.PDLERP}..DYE_ProcessRope_DP_Master A
                    INNER JOIN {DBSource.PDLERP}..DYE_ProcessRope_DP_Child B
                        ON A.DyeingProcessRopeMasterID = B.DyeingProcessRopeMasterID AND ISNULL(B.IsDeleted, 0) = 0
                    WHERE B.ProductionChildDate >= @FirstMonth AND B.ProductionChildDate < @EndExclusive
                        AND B.RopeMachineID IN (1, 2, 3)
                    GROUP BY CAST(B.ProductionChildDate AS DATE), CASE WHEN B.RopeMachineID = 1 THEN 1 ELSE 2 END

                    UNION ALL

                    SELECT CAST(B.ProductionChildDate AS DATE), 'Dyeing',
                           CAST(ROUND(SUM(ISNULL(B.DyeingLengthChild, 0)) * 1.0936, 0) AS BIGINT)
                    FROM {DBSource.PDLERP}..DYE_SlasherDyeing_DP_Master A
                    INNER JOIN {DBSource.PDLERP}..DYE_SlasherDyeing_DP_Child B
                        ON A.SlasherDyeingMasterID = B.SlasherDyeingMasterID AND ISNULL(B.IsDeleted, 0) = 0
                    WHERE B.ProductionChildDate >= @FirstMonth AND B.ProductionChildDate < @EndExclusive
                    GROUP BY CAST(B.ProductionChildDate AS DATE)

                    UNION ALL

                    SELECT C.ProductionDate, 'LCB',
                           CAST(ROUND(SUM(C.BeamLength) * 1.0936, 0) AS BIGINT)
                    FROM LCBBeamLengths C
                    INNER JOIN {DBSource.PDLERP}..PL_PRODUCTION_PLAN_DETAILS B ON C.SubGroupID = B.SUBGROUPID
                    GROUP BY C.ProductionDate

                    UNION ALL

                    SELECT CAST(B.ProductionChildDate AS DATE), 'Sizing',
                           CAST(ROUND(SUM(ISNULL(B.LenghPerBeam, 0)) * 1.0936, 0) AS BIGINT)
                    FROM {DBSource.PDLERP}..SIZ_ProcessRopeMaster A
                    INNER JOIN {DBSource.PDLERP}..SIZ_ProcessRopeChilds B
                        ON A.SizingProcessMasterID = B.SizingProcessMasterID AND ISNULL(B.IsDeleted, 0) = 0
                    WHERE B.ProductionChildDate >= @FirstMonth AND B.ProductionChildDate < @EndExclusive
                    GROUP BY CAST(B.ProductionChildDate AS DATE)

                    UNION ALL

                    SELECT W.ProductionDate, 'Weaving',
                           CAST(ROUND(SUM(ISNULL(A.TOTAL_PROD, 0)) * 1.0936, 0) AS BIGINT)
                    FROM {DBSource.PDLERP}..F_PR_WEAVING_PRODUCTION A
                    INNER JOIN {DBSource.PDLERP}..LOOM_TYPE B ON A.LOOMID = B.LOOMID
                    CROSS APPLY (VALUES (TRY_CONVERT(DATE, A.OPT2))) W(ProductionDate)
                    WHERE W.ProductionDate >= @FirstMonth AND W.ProductionDate < @EndExclusive
                        AND ISNULL(A.IsDeleted, 0) = 0
                        AND B.LOOM_TYPE_NAME IN ('Airjet(190)', 'Airjet(230)', 'Rapier(220)')
                    GROUP BY W.ProductionDate, CASE WHEN B.LOOM_TYPE_NAME = 'Rapier(220)' THEN 1 ELSE 2 END

                    UNION ALL

                    SELECT CAST(B.ProcessDateChilds AS DATE), 'Finishing',
                           CAST(ROUND(SUM(ISNULL(B.LengthOutput, 0)) * 1.0936, 0) AS BIGINT)
                    FROM {DBSource.PDLERP}..FIN_FinishingProcessMaster A
                    INNER JOIN {DBSource.PDLERP}..FIN_FinishingProcessChilds B
                        ON A.FinishingProcessMasterID = B.FinishingProcessMasterID
                        AND ISNULL(B.DELETED, 0) = 0 AND B.FinishTypeID = 17
                    WHERE B.ProcessDateChilds >= @FirstMonth AND B.ProcessDateChilds < @EndExclusive
                    GROUP BY CAST(B.ProcessDateChilds AS DATE)

                    UNION ALL

                    SELECT CAST(ID.ROLL_INSPDATE AS DATE), 'Inspection',
                           CAST(SUM(ISNULL(ID.LENGTH_1, 0) + ISNULL(ID.LENGTH_2, 0) + ISNULL(ID.CUTPCS_YDS, 0)) AS BIGINT)
                    FROM {DBSource.PDLERP}.dbo.F_PR_INSPECTION_PROCESS_MASTER IM
                    INNER JOIN {DBSource.PDLERP}.dbo.F_PR_INSPECTION_PROCESS_DETAILS ID ON IM.INSPID = ID.INSPID
                    WHERE ID.ROLL_INSPDATE >= @FirstMonth AND ID.ROLL_INSPDATE < @EndExclusive
                        AND ID.PROCESS_TYPE IN (1, 11, 13) AND ID.FAB_GRADE IN ('A', 'A2', 'A4')
                    GROUP BY CAST(ID.ROLL_INSPDATE AS DATE)
                )
                SELECT M.MonthStart AS [Month],
                       SUM(CASE WHEN P.StageName = 'Warping' THEN P.Quantity ELSE 0 END) AS Warping,
                       SUM(CASE WHEN P.StageName = 'Dyeing' THEN P.Quantity ELSE 0 END) AS Dyeing,
                       SUM(CASE WHEN P.StageName = 'LCB' THEN P.Quantity ELSE 0 END) AS LCB,
                       SUM(CASE WHEN P.StageName = 'Sizing' THEN P.Quantity ELSE 0 END) AS Sizing,
                       SUM(CASE WHEN P.StageName = 'Weaving' THEN P.Quantity ELSE 0 END) AS Weaving,
                       SUM(CASE WHEN P.StageName = 'Finishing' THEN P.Quantity ELSE 0 END) AS Finishing,
                       SUM(CASE WHEN P.StageName = 'Inspection' THEN P.Quantity ELSE 0 END) AS Inspection
                FROM Months M
                LEFT JOIN DailyStageProduction P
                    ON P.ProductionDate >= M.MonthStart AND P.ProductionDate < DATEADD(MONTH, 1, M.MonthStart)
                GROUP BY M.MonthStart
                ORDER BY M.MonthStart;
            ";

            return await _context.GetDataAsync<ProductionTrendPoint>(strQuery, new { EntryDate = entryDate.Date });
        }

        public Task<List<StyleWisePerformance>> GetStyleWisePerformance()
        {
            return StyleWisePerformanceReport.GetStylesAsync(_context);
        }

        public Task<StyleWisePerformanceDetails?> GetStyleWiseOrderPerformance(
            string styleName, string? snapshotId, int? fabricCode = null)
        {
            return StyleWisePerformanceReport.GetOrdersAsync(_context, styleName, snapshotId, fabricCode);
        }

        public async Task<List<BuyerOutstanding>> GetBuyerOutstanding()
        {
            var teamRows = await _context.GetDataAsync<BuyerOutstandingTeamRow>(BuyerOutstandingQuery.Statement);

            return teamRows
                .GroupBy(row => new { row.BuyerId, row.BuyerName })
                .Select(buyer => new BuyerOutstanding
                {
                    BuyerId = buyer.Key.BuyerId,
                    BuyerName = buyer.Key.BuyerName,
                    PartyAcceptancePending = buyer.Sum(row => row.PartyAcceptancePending),
                    BankAcceptancePending = buyer.Sum(row => row.BankAcceptancePending),
                    PaymentPending = buyer.Sum(row => row.PaymentPending),
                    DocumentsPreparationPending = buyer.Sum(row => row.DocumentsPreparationPending),
                    DocumentWaitingforPartySubmission = buyer.Sum(row => row.DocumentWaitingforPartySubmission),
                    AdvanceDeliveryWithoutLC = buyer.Sum(row => row.AdvanceDeliveryWithoutLC),
                    Teams = buyer
                        .Select(row => new BuyerOutstandingTeam
                        {
                            TeamName = row.TeamName,
                            Value = row.TotalOutstanding
                        })
                        .OrderByDescending(team => team.Value)
                        .ThenBy(team => team.TeamName)
                        .ToList()
                })
                .OrderByDescending(buyer => buyer.TotalOutstanding)
                .ThenBy(buyer => buyer.BuyerName)
                .ToList();
        }
    }
}
