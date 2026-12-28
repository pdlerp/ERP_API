using ERP_API.Interfaces;
using ERP_API.Models;

namespace ERP_API.Services
{
    public class HRMService : IHRMService
    {
        private readonly DapperContext<HRMUnitSummary> _context;

        public HRMService(DapperContext<HRMUnitSummary> context)
        {
            _context = context;
        }

        public async Task<HRMSalarySummary?> GetSalarySummary()
        {
            string query = $@"
                DECLARE @LastMonth date = DATEADD(MONTH, -1, GETDATE());

                SELECT a.SalaryMonth, a.SalaryYear,
                    MonthName     = FORMAT(@LastMonth, 'MMMM', 'en-US'),
                    TotalEmployee = COUNT(DISTINCT a.EmployeeID),
                    TotalUnit     = COUNT(DISTINCT a.UnitID),
                    TotalCompany  = COUNT(DISTINCT u.CompanyID),
                    TotalSalary   = SUM(ISNULL(a.NetPaymentBank, 0) + ISNULL(a.NetPaymentCash, 0))
                FROM {DBSource.PDLHRM}..pay_MonthlySalary a
                INNER JOIN {DBSource.PDLHRM}..bas_UnitInfo u ON u.UnitID = a.UnitID
                WHERE a.SalaryMonth = MONTH(@LastMonth)
                  AND a.SalaryYear = YEAR(@LastMonth)
                GROUP BY a.SalaryMonth, a.SalaryYear;";

            return await _context.GetSingleDataAsync<HRMSalarySummary>(query);
        }

        public async Task<List<HRMPayrollComposition>> GetPayrollComposition()
        {
            string query = $@"
                DECLARE @LastMonth DATE = DATEADD(MONTH,-1,GETDATE());
                DECLARE @SalaryMonth INT = MONTH(@LastMonth);
                DECLARE @SalaryYear INT = YEAR(@LastMonth);
                DECLARE @BaseMonth DATE = DATEFROMPARTS(@SalaryYear,@SalaryMonth,1);

                DROP TABLE IF EXISTS #Cycles, #OT;

                -- Unit salary cycles
                SELECT UnitID,
                    DateFrom = CASE UnitID
                        WHEN 9 THEN DATEADD(DAY,25,DATEADD(MONTH,-1,@BaseMonth))
                        WHEN 10 THEN DATEADD(DAY,15,DATEADD(MONTH,-1,@BaseMonth))
                        WHEN 11 THEN DATEADD(DAY,5,@BaseMonth)
                        ELSE @BaseMonth
                    END,
                    DateTo = CASE UnitID
                        WHEN 9 THEN DATEADD(DAY,24,@BaseMonth)
                        WHEN 10 THEN DATEADD(DAY,14,@BaseMonth)
                        WHEN 11 THEN DATEADD(DAY,4,DATEADD(MONTH,1,@BaseMonth))
                        ELSE EOMONTH(@BaseMonth)
                    END
                INTO #Cycles
                FROM {DBSource.PDLHRM}.dbo.bas_UnitInfo;

                -- Combined off-day OT and extra OT hours
                SELECT EmployeeID,UnitID,
                    OffDayHours = SUM(OffDayHours),
                    ExtraHours = SUM(ExtraHours)
                INTO #OT
                FROM
                (
                    SELECT a.EmployeeID,a.UnitID,
                        OffDayHours = CASE
                            WHEN (ISNULL(a.IsWeekOff,0)=1 AND a.SectionID!=237)
                              OR (a.UnitID=11 AND a.WorkDay='2026-11-07')
                            THEN ISNULL(a.OTHourWeekend,0)
                            ELSE 0
                        END,
                        ExtraHours = CASE
                            WHEN a.UnitID IN (9,10,11)
                                 AND a.SectionID!=237
                                 AND a.DesignationID IN (110,116,363)
                            THEN ISNULL(a.OtHours,0)
                            WHEN a.UnitID IN (9,10,11)
                                 AND a.SectionID!=237
                                 AND a.WorkDay>'2025-09-05'
                                 AND a.OtHours>3
                            THEN CAST(a.OtHours-3 AS INT)
                            WHEN a.UnitID IN (1,20)
                                 AND a.OtHours>4
                            THEN CAST(a.OtHours-4 AS INT)
                            ELSE 0
                        END
                    FROM {DBSource.PDLHRM}.dbo.att_DailyAttendance a WITH (NOLOCK)
                    INNER JOIN #Cycles c ON c.UnitID=a.UnitID
                        AND a.WorkDay BETWEEN c.DateFrom AND c.DateTo

                    UNION ALL

                    SELECT m.EmployeeID,m.UnitID,0,ISNULL(m.ExtraOTHour,0)
                    FROM {DBSource.PDLHRM}.dbo.att_ExtraOTHour m WITH (NOLOCK)
                    INNER JOIN #Cycles c ON c.UnitID=m.UnitID
                        AND m.WorkDay BETWEEN c.DateFrom AND c.DateTo
                    WHERE ISNULL(m.IsDeleted,0)=0
                ) src
                GROUP BY EmployeeID,UnitID;

                SELECT
                    SalaryMonth = @SalaryMonth,
                    SalaryYear = @SalaryYear,
                    MonthName = FORMAT(@BaseMonth,'MMMM yyyy','en-US'),
                    v.Category,
                    v.Amount,
                    AmountInMillions = CAST(ROUND(v.Amount/1000000.0,2) AS DECIMAL(18,2)),
                    Percentage = CAST(ISNULL(ROUND((v.Amount*100.0)/
                        NULLIF(t.TotalNetPayable,0),1),0) AS DECIMAL(9,1)),
                    t.TotalNetPayable
                FROM
                (
                    SELECT
                        TotalNetPayable =
                            SUM(ISNULL(s.NetPaymentBank,0)+ISNULL(s.NetPaymentCash,0))
                            + SUM(CASE WHEN ISNULL(b.SalaryStatus,0)=0
                                  THEN ROUND(ISNULL(ot.OffDayHours,0)*ISNULL(s.OTRate,0),0)
                                     + ROUND(ISNULL(ot.ExtraHours,0)*ISNULL(s.OTRate,0),0)
                                  ELSE 0 END),
                        BasicSalary =
                            SUM(ISNULL(s.NetPaymentBank,0)+ISNULL(s.NetPaymentCash,0))
                            - SUM(ISNULL(s.OTAmount,0)),
                        OTPayment = SUM(ISNULL(s.OTAmount,0)),
                        ExtraOT =
                            SUM(CASE WHEN ISNULL(b.SalaryStatus,0)=0
                                THEN ROUND(ISNULL(ot.OffDayHours,0)*ISNULL(s.OTRate,0),0)
                                   + ROUND(ISNULL(ot.ExtraHours,0)*ISNULL(s.OTRate,0),0)
                                ELSE 0 END)
                    FROM {DBSource.PDLHRM}.dbo.pay_MonthlySalary s
                    LEFT JOIN {DBSource.PDLHRM}.dbo.vw_EmployeeInfo b ON b.EmployeeID=s.EmployeeID
                    LEFT JOIN #OT ot ON ot.EmployeeID=s.EmployeeID AND ot.UnitID=b.UnitID
                    WHERE s.SalaryMonth=@SalaryMonth
                      AND s.SalaryYear=@SalaryYear
                ) t
                CROSS APPLY
                (
                    VALUES
                        (1,'Basic Salary',t.BasicSalary),
                        (2,'OT Payment',t.OTPayment),
                        (3,'Extra OT',t.ExtraOT)
                ) v(SL,Category,Amount)
                ORDER BY v.SL;

                DROP TABLE IF EXISTS #Cycles, #OT;";

            return await _context.GetDataAsync<HRMPayrollComposition>(query);
        }

        public async Task<List<HRMPayrollTrend>> GetPayrollTrend()
        {
            string query = $@"
                DECLARE @CurrentMonth DATE = DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1);
                DROP TABLE IF EXISTS #Last6, #Cycles, #OT, #Salary;

                -- 1. Previous 6 Completed Months
                SELECT
                    SalaryYear = YEAR(A.BaseMonth),
                    SalaryMonth = MONTH(A.BaseMonth),
                    A.BaseMonth,
                    MonthName = FORMAT(A.BaseMonth,'MMMM yyyy','en-US'),
                    MonthLabel = FORMAT(A.BaseMonth,'MMM-yy','en-US')
                INTO #Last6
                FROM
                (
                    SELECT DATEADD(MONTH,-V.n,@CurrentMonth) BaseMonth
                    FROM (VALUES (1),(2),(3),(4),(5),(6)) V(n)
                ) A;

                -- 2. Monthly Salary Information
                SELECT
                    S.SalaryYear,
                    S.SalaryMonth,
                    S.EmployeeID,
                    S.UnitID,
                    GrossSalary = ISNULL(S.GrossSalaryBank,0)
                                + ISNULL(S.GrossSalaryCash,0),
                    NetPayable = ISNULL(S.NetPaymentBank,0)
                               + ISNULL(S.NetPaymentCash,0),
                    OTAmount = ISNULL(S.OTAmount,0),
                    OTRate = ISNULL(S.OTRate,0)
                INTO #Salary
                FROM {DBSource.PDLHRM}.dbo.pay_MonthlySalary S
                INNER JOIN #Last6 M ON M.SalaryYear=S.SalaryYear
                                   AND M.SalaryMonth=S.SalaryMonth;

                -- 3. Month + Unit Salary Cycles
                SELECT
                    M.SalaryYear,
                    M.SalaryMonth,
                    U.UnitID,
                    DateFrom = CASE U.UnitID
                        WHEN 9 THEN DATEADD(DAY,25,DATEADD(MONTH,-1,M.BaseMonth))
                        WHEN 10 THEN DATEADD(DAY,15,DATEADD(MONTH,-1,M.BaseMonth))
                        WHEN 11 THEN DATEADD(DAY,5,M.BaseMonth)
                        ELSE M.BaseMonth
                    END,
                    DateTo = CASE U.UnitID
                        WHEN 9 THEN DATEADD(DAY,24,M.BaseMonth)
                        WHEN 10 THEN DATEADD(DAY,14,M.BaseMonth)
                        WHEN 11 THEN DATEADD(DAY,4,DATEADD(MONTH,1,M.BaseMonth))
                        ELSE EOMONTH(M.BaseMonth)
                    END
                INTO #Cycles
                FROM #Last6 M
                CROSS JOIN {DBSource.PDLHRM}.dbo.bas_UnitInfo U;

                -- 4. Combined Off-Day OT & Extra OT Hours
                SELECT
                    SalaryYear,
                    SalaryMonth,
                    EmployeeID,
                    UnitID,
                    OffDayHours = SUM(OffDayHours),
                    ExtraHours = SUM(ExtraHours)
                INTO #OT
                FROM
                (
                    SELECT
                        C.SalaryYear,
                        C.SalaryMonth,
                        A.EmployeeID,
                        A.UnitID,
                        OffDayHours = CASE
                            WHEN (ISNULL(A.IsWeekOff,0)=1 AND A.SectionID!=237)
                              OR (A.UnitID=11 AND A.WorkDay='2026-11-07')
                            THEN ISNULL(A.OTHourWeekend,0)
                            ELSE 0
                        END,
                        ExtraHours = CASE
                            WHEN A.UnitID IN (9,10,11)
                                 AND A.SectionID!=237
                                 AND A.DesignationID IN (110,116,363)
                            THEN ISNULL(A.OtHours,0)
                            WHEN A.UnitID IN (9,10,11)
                                 AND A.SectionID!=237
                                 AND A.WorkDay>'2025-09-05'
                                 AND A.OtHours>3
                            THEN CAST(A.OtHours-3 AS INT)
                            WHEN A.UnitID IN (1,20)
                                 AND A.OtHours>4
                            THEN CAST(A.OtHours-4 AS INT)
                            ELSE 0
                        END
                    FROM {DBSource.PDLHRM}.dbo.att_DailyAttendance A
                    INNER JOIN #Cycles C ON C.UnitID=A.UnitID
                        AND A.WorkDay>=C.DateFrom
                        AND A.WorkDay<DATEADD(DAY,1,C.DateTo)
                    UNION ALL
                    SELECT
                        C.SalaryYear,
                        C.SalaryMonth,
                        M.EmployeeID,
                        M.UnitID,
                        0,
                        ISNULL(M.ExtraOTHour,0)
                    FROM {DBSource.PDLHRM}.dbo.att_ExtraOTHour M
                    INNER JOIN #Cycles C ON C.UnitID=M.UnitID
                        AND M.WorkDay>=C.DateFrom
                        AND M.WorkDay<DATEADD(DAY,1,C.DateTo)
                    WHERE ISNULL(M.IsDeleted,0)=0
                ) A
                GROUP BY SalaryYear,SalaryMonth,EmployeeID,UnitID;

                -- 5. Temp Table Index
                CREATE UNIQUE CLUSTERED INDEX IX_OT
                ON #OT(SalaryYear,SalaryMonth,EmployeeID,UnitID);

                -- 6. Final Monthly Salary Trend
                SELECT
                    M.SalaryYear,
                    M.SalaryMonth,
                    M.MonthName,
                    M.MonthLabel,
                    TotalEmployee = ISNULL(A.TotalEmployee,0),
                    GrossSalary = A.GrossSalary+A.OffDayOT+A.ExtraOT,
                    NetPayable = A.NetPayable+A.OffDayOT+A.ExtraOT,
                    OTPayment = A.OTPayment,
                    OffDayOT = A.OffDayOT,
                    ExtraOT = A.ExtraOT,
                    TotalOTPayment = A.OTPayment+A.OffDayOT+A.ExtraOT,
                    GrossSalaryInMillions = CAST(
                        (A.GrossSalary+A.OffDayOT+A.ExtraOT)/1000000.0
                        AS DECIMAL(18,2)
                    ),
                    NetPayableInMillions = CAST(
                        (A.NetPayable+A.OffDayOT+A.ExtraOT)/1000000.0
                        AS DECIMAL(18,2)
                    )
                FROM #Last6 M
                LEFT JOIN
                (
                    SELECT
                        S.SalaryYear,
                        S.SalaryMonth,
                        TotalEmployee = COUNT(DISTINCT S.EmployeeID),
                        GrossSalary = SUM(S.GrossSalary),
                        NetPayable = SUM(S.NetPayable),
                        OTPayment = SUM(S.OTAmount),
                        OffDayOT = SUM(
                            CASE WHEN B.EmployeeID IS NOT NULL
                            THEN ROUND(ISNULL(OT.OffDayHours,0)*S.OTRate,0)
                            ELSE 0 END
                        ),
                        ExtraOT = SUM(
                            CASE WHEN B.EmployeeID IS NOT NULL
                            THEN ROUND(ISNULL(OT.ExtraHours,0)*S.OTRate,0)
                            ELSE 0 END
                        )
                    FROM #Salary S
                    LEFT JOIN
                    (
                        SELECT DISTINCT EmployeeID
                        FROM {DBSource.PDLHRM}.dbo.vw_EmployeeInfo
                        WHERE ISNULL(SalaryStatus,0)=0
                    ) B ON B.EmployeeID=S.EmployeeID
                    LEFT JOIN #OT OT ON OT.SalaryYear=S.SalaryYear
                                     AND OT.SalaryMonth=S.SalaryMonth
                                     AND OT.EmployeeID=S.EmployeeID
                                     AND OT.UnitID=S.UnitID
                    GROUP BY S.SalaryYear,S.SalaryMonth
                ) A ON A.SalaryYear=M.SalaryYear
                   AND A.SalaryMonth=M.SalaryMonth
                ORDER BY M.BaseMonth ASC;
                DROP TABLE IF EXISTS #Last6, #Cycles, #OT, #Salary;";

            return await _context.GetDataAsync<HRMPayrollTrend>(query);
        }

        public async Task<List<HRMUnitSummary>> GetUnitWiseSalarySummary()
        {
            // Employee count and salary are sample values per unit.
            string query = $@"
                SELECT B.CompanyName, A.UnitID, A.UnitName, 100 AS EmployeeCount, 1000 AS SalaryAmount
                FROM {DBSource.PDLHRM}..bas_UnitInfo A
                INNER JOIN {DBSource.PDLHRM}..bas_Company B ON A.CompanyID = B.CompanyID AND B.CompanyID <> 7
                ORDER BY B.CompanyName, A.UnitID";

            return await _context.GetDataAsync<HRMUnitSummary>(query);
        }
    }
}
