USE [jetf];
GO

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

-- 每次重轉一天。@EndDate 不含當日。排程及手動轉檔共用相同的三個參數。
-- 沿用 SEA_ORDER_ORIGINAL_INDEX_3、PK_SEA_ORDER_ORIGINAL 及 FEE_MASTER 的 IDX_forUpdate2。
ALTER PROCEDURE [dbo].[SP_Insert_Income_Report_Sea]
    @DataDate nvarchar(8),
    @StartDate date,
    @EndDate date
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF DATEDIFF(DAY, CONVERT(datetime, @DataDate), GETDATE()) >= 120
        RETURN;

    BEGIN TRY
        DECLARE @StartedAt datetime2(7) = SYSDATETIME();

        -- 先限制簽收日期，再取同一主號、袋號在此期間內最後一次清關的資料。
        SELECT DATA_TYPE, MAIN_NUMBER, BAG_NUMBER
        INTO #SeaClearance
        FROM
        (
            SELECT
                c.DATA_TYPE, c.MAIN_NUMBER, c.BAG_NUMBER,
                ROW_NUMBER() OVER
                (
                    PARTITION BY c.MAIN_NUMBER, c.BAG_NUMBER
                    ORDER BY c.MODIFY_TIME DESC, c.MODIFY_SEQ DESC
                ) AS RN
            FROM [DATA_CENTER].[dbo].[CLEARANCE_INFO] AS c
            WHERE c.SIGN_IN_TIME >= @StartDate
              AND c.SIGN_IN_TIME < @EndDate
              AND c.DATA_TYPE NOT IN ('ftz', 'tact')
        ) AS latest
        WHERE RN = 1
        OPTION (RECOMPILE, MAXDOP 1);

        CREATE UNIQUE NONCLUSTERED INDEX IX_SeaClearance
            ON #SeaClearance (MAIN_NUMBER, BAG_NUMBER) INCLUDE (DATA_TYPE);

        DECLARE @ClearanceAt datetime2(7) = SYSDATETIME();

        -- 先從涵蓋主號、袋號及 ROW_ID 的索引找出符合條件的原單，保留每一筆明細。
        SELECT c.DATA_TYPE, c.MAIN_NUMBER, c.BAG_NUMBER, o.ROW_ID
        INTO #SeaOrderKeys
        FROM #SeaClearance AS c
        INNER JOIN [DATA_CENTER].[dbo].[SEA_ORDER_ORIGINAL] AS o
            WITH (INDEX(SEA_ORDER_ORIGINAL_INDEX_3), FORCESEEK)
            ON o.MAINNUMBER = c.MAIN_NUMBER
           AND o.BL_NO = c.BAG_NUMBER
        OPTION (RECOMPILE, MAXDOP 1);

        CREATE UNIQUE CLUSTERED INDEX IX_SeaOrderKeys ON #SeaOrderKeys (ROW_ID);

        -- 原單通常連續匯入。每 1024 個流水號只讀取命中範圍，減少逐筆回表的隨機讀取。
        SELECT MIN(ROW_ID) AS FirstId, MAX(ROW_ID) AS LastId
        INTO #SeaOrderRanges
        FROM #SeaOrderKeys
        GROUP BY ROW_ID / 1024;

        -- 先依範圍讀取叢集索引，再用精確的原單鍵排除區間內其他明細。
        SELECT
            k.DATA_TYPE, k.BAG_NUMBER, o.BL_NO, o.DESPATCH_NAME,
            o.TRANS_NAME, o.JETF_SERIAL, o.GW
        INTO #SeaOrders
        FROM #SeaOrderRanges AS r
        INNER JOIN [DATA_CENTER].[dbo].[SEA_ORDER_ORIGINAL] AS o
            WITH (INDEX(PK_SEA_ORDER_ORIGINAL), FORCESEEK)
            ON o.ROW_ID BETWEEN r.FirstId AND r.LastId
        INNER JOIN #SeaOrderKeys AS k
            ON k.ROW_ID = o.ROW_ID
           AND k.MAIN_NUMBER = o.MAINNUMBER
           AND k.BAG_NUMBER = o.BL_NO
        OPTION (FORCE ORDER, RECOMPILE, MAXDOP 1);

        DECLARE @OrderRows int = @@ROWCOUNT, @OrdersAt datetime2(7) = SYSDATETIME();

        -- 同一單號與袋號只查一次費用。只對查詢鍵去重，保留原本一對多的費用資料。
        SELECT DISTINCT JETF_SERIAL, BL_NO
        INTO #SeaFeeKeys
        FROM #SeaOrders
        WHERE JETF_SERIAL IS NOT NULL
        OPTION (MAXDOP 1);

        SELECT f.DLV_INV, f.TRACKINGNO, f.FEE, f.TAX1, f.TAX2, f.CCFEE
        INTO #SeaFees
        FROM #SeaFeeKeys AS k
        INNER JOIN [jetf].[dbo].[FEE_MASTER] AS f WITH (INDEX(IDX_forUpdate2), FORCESEEK)
            ON f.DLV_INV = k.JETF_SERIAL
           AND f.TRACKINGNO = k.BL_NO
           AND f.DOWNLOAD = 1
        OPTION (RECOMPILE, MAXDOP 1);

        DECLARE @FeesAt datetime2(7) = SYSDATETIME();

        -- 沿用原報表的計費分組，同一組內同一單號的費用只計一次。
        ;WITH Base AS
        (
            SELECT
                o.DATA_TYPE, o.DESPATCH_NAME AS DESPATCH_NO, o.TRANS_NAME,
                o.JETF_SERIAL, o.GW, o.BAG_NUMBER, cm.TRANS_NO, cm.INCLUDE_TAX,
                cp.TARIFF, cp.CC, f.FEE, f.TAX1, f.TAX2, f.CCFEE,
                ROW_NUMBER() OVER
                (
                    PARTITION BY o.DATA_TYPE, o.DESPATCH_NAME, o.TRANS_NAME,
                                 cm.TRANS_NO, cm.INCLUDE_TAX, cp.TARIFF, cp.CC, o.JETF_SERIAL
                    ORDER BY o.JETF_SERIAL
                ) AS RN_FEE
            FROM #SeaOrders AS o
            LEFT JOIN #SeaFees AS f
                ON f.DLV_INV = o.JETF_SERIAL
               AND f.TRACKINGNO = o.BL_NO
            LEFT JOIN [jetf].[dbo].[customer_master] AS cm
                ON cm.CUST_ID = o.DESPATCH_NAME
               AND cm.TRANS_NAME = o.TRANS_NAME
               AND cm.TRAN_TYPE = N'海運'
            LEFT JOIN [jetf].[dbo].[customer_price] AS cp
                ON cp.CUST_ID = o.DESPATCH_NAME
               AND cp.TRAN_TYPE = N'進口海快'
               AND cp.INCLUDE_TAX = cm.INCLUDE_TAX
        ),
        Agg AS
        (
            SELECT
                DATA_TYPE, DESPATCH_NO, TRANS_NO, TRANS_NAME, INCLUDE_TAX, TARIFF, CC,
                SUM(GW) AS TOTAL_GW,
                COUNT(DISTINCT BAG_NUMBER) AS TOTAL_BAG_NUMBER,
                COUNT(DISTINCT JETF_SERIAL) AS TOTAL_COUNT,
                SUM(CASE WHEN RN_FEE = 1 THEN ISNULL(FEE, 0) ELSE 0 END) AS TOTAL_FEE,
                SUM(CASE WHEN RN_FEE = 1 THEN ISNULL(TAX1, 0) + ISNULL(TAX2, 0) ELSE 0 END) AS TOTAL_TAX,
                SUM(CASE WHEN RN_FEE = 1 THEN ISNULL(CCFEE, 0) ELSE 0 END) AS TOTAL_CCFEE
            FROM Base
            GROUP BY DATA_TYPE, DESPATCH_NO, TRANS_NO, TRANS_NAME, INCLUDE_TAX, TARIFF, CC
        )
        SELECT
            g.DATA_TYPE, g.DESPATCH_NO,
            [jetf].[dbo].[GetCUSTOMER](N'海運', g.DESPATCH_NO) AS DESPATCH_NAME,
            g.TRANS_NO, g.TRANS_NAME, g.INCLUDE_TAX, g.TARIFF, g.CC,
            CEILING(g.TOTAL_GW * g.TARIFF) AS TOTAL_TARIFF,
            CEILING(g.TOTAL_GW * g.CC) AS TOTAL_CC,
            g.TOTAL_FEE, CEILING(g.TOTAL_FEE / 1.05) AS TOTAL_FEE2,
            g.TOTAL_TAX, g.TOTAL_CCFEE, g.TOTAL_GW, g.TOTAL_BAG_NUMBER, g.TOTAL_COUNT
        INTO #SeaIncome
        FROM Agg AS g
        OPTION (RECOMPILE, MAXDOP 1);

        DECLARE @SummaryAt datetime2(7) = SYSDATETIME();

        -- 彙總完成才開始交易。即使當日無資料，也必須清除舊海運報表，保留空運資料。
        BEGIN TRANSACTION;

        DELETE FROM [jetf].[dbo].[Income_Report] WITH (HOLDLOCK)
        WHERE TRAN_TYPE = N'進口海快'
          AND DataDate = @DataDate;

        INSERT INTO [jetf].[dbo].[Income_Report]
        (
            DataDate, TRAN_TYPE, DATA_TYPE, DESPATCH_NO, DESPATCH_NAME,
            TRANS_NO, TRANS_NAME, INCLUDE_TAX, TARIFF, CC, TOTAL_TARIFF, TOTAL_CC,
            TOTAL_FEE, TOTAL_FEE2, TOTAL_TAX, TOTAL_CCFEE, TOTAL_GW, TOTAL_BAG_NUMBER, TOTAL_COUNT
        )
        SELECT
            @DataDate, N'進口海快', DATA_TYPE, DESPATCH_NO, DESPATCH_NAME,
            TRANS_NO, TRANS_NAME, INCLUDE_TAX, TARIFF, CC, TOTAL_TARIFF, TOTAL_CC,
            TOTAL_FEE, TOTAL_FEE2, TOTAL_TAX, TOTAL_CCFEE, TOTAL_GW, TOTAL_BAG_NUMBER, TOTAL_COUNT
        FROM #SeaIncome;

        DECLARE @ReportRows int = @@ROWCOUNT;
        COMMIT TRANSACTION;

        -- 透過 SqlConnection.InfoMessage 傳回排程，維持原有參數及結果集。
        PRINT CONCAT(
            N'[IncomeSea] 資料日期=', @DataDate, N'，原單明細=', @OrderRows, N'，報表筆數=', @ReportRows,
            N'，清關=', DATEDIFF(MILLISECOND, @StartedAt, @ClearanceAt),
            N' ms，原單=', DATEDIFF(MILLISECOND, @ClearanceAt, @OrdersAt),
            N' ms，費用=', DATEDIFF(MILLISECOND, @OrdersAt, @FeesAt),
            N' ms，彙總=', DATEDIFF(MILLISECOND, @FeesAt, @SummaryAt),
            N' ms，寫入=', DATEDIFF(MILLISECOND, @SummaryAt, SYSDATETIME()), N' ms');
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO
