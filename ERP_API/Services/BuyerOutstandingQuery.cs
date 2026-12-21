using ERP_API.Models;

namespace ERP_API.Services
{
    internal static class BuyerOutstandingQuery
    {
        internal static readonly string Statement = $@"
            SET NOCOUNT ON;

            ;WITH BuyerPIs AS
            (
                SELECT P.PIID, P.BUYERID AS BuyerId, B.BUYER_NAME AS BuyerName,
                       COALESCE(NULLIF(T.TeamShortName, ''), NULLIF(T.TEAM_NAME, ''), 'Unassigned') AS TeamName
                FROM {DBSource.PDLERP}..COM_EX_PIMASTER P
                INNER JOIN {DBSource.PDLERP}..BAS_BUYERINFO B ON B.BUYERID = P.BUYERID
                INNER JOIN {DBSource.PDLERP}..BAS_BRANDINFO BR ON BR.BRANDID = P.BRANDID
                INNER JOIN {DBSource.PDLERP}..MKT_TEAM M ON M.MKT_TEAMID = P.TEAM_PERSONID
                LEFT JOIN {DBSource.PDLERP}..BAS_TEAMINFO T ON T.TEAMID = M.TEAMID
            ),
            LCPIs AS
            (
                SELECT DISTINCT L.LCID, D.PIID, ISNULL(L.IS_LOCKED, 0) AS IsLocked
                FROM {DBSource.PDLERP}..COM_EX_LCINFO L
                INNER JOIN {DBSource.PDLERP}..COM_EX_LCDETAILS D ON D.LCID = L.LCID
                    AND ISNULL(D.ISDELETE, 0) = 0
                INNER JOIN BuyerPIs P ON P.PIID = D.PIID
                WHERE ISNULL(L.IS_LC_CANCELLED, 0) = 0
                    AND EXISTS
                    (
                        SELECT 1 FROM {DBSource.PDLERP}..COM_EX_PI_DETAILS SO
                        WHERE SO.PIID = D.PIID AND SO.SO_STATUS = 1
                    )
                    AND
                    (
                        NOT EXISTS
                        (
                            SELECT 1 FROM {DBSource.PDLERP}..COM_EX_INVOICEMASTER AM
                            WHERE AM.LCID = L.LCID
                        )
                        OR EXISTS
                        (
                            SELECT 1 FROM {DBSource.PDLERP}..COM_EX_INVOICEMASTER AM
                            WHERE AM.LCID = L.LCID AND ISNULL(AM.IS_INV_CANCELLED, 0) = 0
                        )
                    )
            ),
            InvoiceLines AS
            (
                SELECT P.PIID, P.IsLocked, ISNULL(D.AMOUNT, 0) AS Amount,
                       I.DOC_SUB_DATE, I.DOC_RCV_DATE, I.BNK_ACC_DATE, I.PRCDATE, I.MATUDATE
                FROM {DBSource.PDLERP}..COM_EX_INVDETAILS D
                INNER JOIN {DBSource.PDLERP}..COM_EX_INVOICEMASTER I ON I.INVID = D.INVID
                INNER JOIN {DBSource.PDLERP}..COM_EX_PI_DETAILS SO ON SO.TRNSID = D.PIIDD_TRNSID
                    AND SO.SO_STATUS = 1
                INNER JOIN LCPIs P ON P.LCID = I.LCID AND P.PIID = SO.PIID
                WHERE ISNULL(D.IS_DELETED, 0) = 0 AND ISNULL(I.IS_INV_CANCELLED, 0) = 0
            ),
            InvoicesByPI AS
            (
                SELECT PIID,
                       PartyAcceptancePending = SUM(CASE WHEN DOC_SUB_DATE IS NOT NULL AND DOC_RCV_DATE IS NULL THEN Amount ELSE 0 END),
                       BankAcceptancePending = SUM(CASE WHEN DOC_RCV_DATE IS NOT NULL AND BNK_ACC_DATE IS NULL THEN Amount ELSE 0 END),
                       PaymentPending = SUM(CASE WHEN PRCDATE IS NULL AND MATUDATE IS NOT NULL THEN Amount ELSE 0 END),
                       DocumentWaitingforPartySubmission = SUM(CASE WHEN DOC_SUB_DATE IS NULL THEN Amount ELSE 0 END),
                       OpenLCInvoiceAmount = SUM(CASE WHEN IsLocked = 0 THEN Amount ELSE 0 END)
                FROM InvoiceLines
                GROUP BY PIID
            ),
            OpenLCPI AS
            (
                SELECT DISTINCT PIID FROM LCPIs WHERE IsLocked = 0
            ),
            DeliveryByPI AS
            (
                SELECT H.PIID,
                       DeliveryAmount = SUM((ISNULL(H.DeliveredQty, 0) - ISNULL(H.CompensationQty, 0)) * ISNULL(H.UNITPRICE, 0))
                FROM {DBSource.PDLERP}.dbo.vw_PIDelivery H
                INNER JOIN OpenLCPI P ON P.PIID = H.PIID
                GROUP BY H.PIID
            ),
            PendingPreparation AS
            (
                -- The delivery view is PI-wise. Count each PI delivery once across its open LCs.
                SELECT P.PIID,
                       DocumentsPreparationPending = CAST(ISNULL(D.DeliveryAmount, 0) AS DECIMAL(28,6))
                           - CAST(ISNULL(I.OpenLCInvoiceAmount, 0) AS DECIMAL(28,6))
                FROM OpenLCPI P
                LEFT JOIN DeliveryByPI D ON D.PIID = P.PIID
                LEFT JOIN InvoicesByPI I ON I.PIID = P.PIID
            ),
            AdvanceDelivery AS
            (
                SELECT M.PIID,
                       AdvanceDeliveryWithoutLC = SUM(
                           (CASE WHEN U.UNAME = 'YDS' THEN ISNULL(M.TOTAL_YARD, 0) ELSE ISNULL(M.TOTAL_MTR, 0) END)
                           * ISNULL(D.UNITPRICE, 0))
                FROM {DBSource.PDLERP}..F_FS_DELIVERYCHALLAN_PACK_MASTER M
                INNER JOIN BuyerPIs P ON P.PIID = M.PIID
                INNER JOIN {DBSource.PDLERP}..COM_EX_PI_DETAILS D ON D.TRNSID = M.SO_NO
                    AND ISNULL(D.IS_DELETED, 0) = 0
                INNER JOIN {DBSource.PDLERP}..F_FS_ISSUE_TYPE T ON T.ID = M.ISSUE_TYPE
                LEFT JOIN {DBSource.PDLERP}..ACC_LOCAL_DOMASTER LDO ON LDO.TRNSID = M.DOID_LOCAL
                LEFT JOIN {DBSource.PDLERP}..F_BAS_UNITS U ON U.UID = D.UNIT
                WHERE M.DC_NO IS NOT NULL AND ISNULL(M.CHALLAN_CANCEL, 0) = 0
                    AND
                    (
                        (T.ISSUE_TYPE = 'EXPORT' AND M.DOID IS NULL
                            AND ISNULL(M.IsAdjustLocalDo, 0) = 0 AND ISNULL(M.IsAdvancedReturned, 0) = 0)
                        OR (T.ISSUE_TYPE = 'LOCAL' AND
                            CASE
                                WHEN M.DELIVERY_TYPE = 4 THEN M.DOID_LOCAL
                                WHEN M.DELIVERY_TYPE = 3 AND ISNULL(LDO.IS_COMPENSATION, 0) = 0 THEN M.DOID
                                WHEN M.DELIVERY_TYPE = 3 AND ISNULL(LDO.IS_COMPENSATION, 0) = 1 THEN M.DOID_LOCAL
                            END IS NULL)
                        OR (T.ISSUE_TYPE = 'PDL GARMENTS' AND M.DOID_LOCAL IS NULL)
                    )
                    AND NOT EXISTS
                    (
                        SELECT 1 FROM {DBSource.PDLERP}..F_FS_DELIVERY_ADJUSTMENT_DETAILS A
                        WHERE A.D_CHALLANID = M.D_CHALLANID AND ISNULL(A.IsDeleted, 0) = 0
                    )
                    AND NOT EXISTS
                    (
                        SELECT 1 FROM {DBSource.PDLERP}..COM_EX_SCPIDETAILS S WHERE S.TRNSID = D.TRNSID
                    )
                GROUP BY M.PIID
            ),
            BuyerTeamAmounts AS
            (
                SELECT P.BuyerId, P.BuyerName, P.TeamName,
                       PartyAcceptancePending = CAST(SUM(ISNULL(I.PartyAcceptancePending, 0)) AS DECIMAL(19,2)),
                       BankAcceptancePending = CAST(SUM(ISNULL(I.BankAcceptancePending, 0)) AS DECIMAL(19,2)),
                       PaymentPending = CAST(SUM(ISNULL(I.PaymentPending, 0)) AS DECIMAL(19,2)),
                       DocumentsPreparationPending = CAST(SUM(ISNULL(D.DocumentsPreparationPending, 0)) AS DECIMAL(19,2)),
                       DocumentWaitingforPartySubmission = CAST(SUM(ISNULL(I.DocumentWaitingforPartySubmission, 0)) AS DECIMAL(19,2)),
                       AdvanceDeliveryWithoutLC = CAST(SUM(ISNULL(A.AdvanceDeliveryWithoutLC, 0)) AS DECIMAL(19,2))
                FROM BuyerPIs P
                LEFT JOIN InvoicesByPI I ON I.PIID = P.PIID
                LEFT JOIN PendingPreparation D ON D.PIID = P.PIID
                LEFT JOIN AdvanceDelivery A ON A.PIID = P.PIID
                WHERE I.PIID IS NOT NULL OR D.PIID IS NOT NULL OR A.PIID IS NOT NULL
                GROUP BY P.BuyerId, P.BuyerName, P.TeamName
            )
            SELECT BuyerId, BuyerName, TeamName, PartyAcceptancePending, BankAcceptancePending,
                   PaymentPending, DocumentsPreparationPending, DocumentWaitingforPartySubmission,
                   AdvanceDeliveryWithoutLC
            FROM BuyerTeamAmounts
            WHERE PartyAcceptancePending <> 0 OR BankAcceptancePending <> 0 OR PaymentPending <> 0
               OR DocumentsPreparationPending <> 0 OR DocumentWaitingforPartySubmission <> 0
               OR AdvanceDeliveryWithoutLC <> 0;";
    }
}
