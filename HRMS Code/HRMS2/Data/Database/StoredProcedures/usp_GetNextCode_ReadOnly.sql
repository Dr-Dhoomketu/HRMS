CREATE OR ALTER PROCEDURE [dbo].[usp_GetNextCode_ReadOnly]
(
    @CompanyId      INT,
    @LocationId     INT = NULL,
    @FieldName      NVARCHAR(100),
    @FinancialYear  INT = 0,
    @NextCode       NVARCHAR(200) OUTPUT,
    @NumberSeriesId INT OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE 
        @PreText        NVARCHAR(20),
        @PostText       NVARCHAR(20),
        @DisplayFormat  NVARCHAR(50),
        @Padding        INT,
        @SeqNo          INT;

    -- Normalize FY
    IF @FinancialYear = 0
        SET @FinancialYear = NULL;

    ;WITH CandidateSeries AS
    (
        SELECT
            ns.PreText,
            ns.PostText,
            ns.DisplayFormat,
            ns.Padding,
			ns.NumberSeriesId,
            SeqNo = CASE 
                        WHEN ns.NextSeqNo IS NULL OR ns.NextSeqNo = 0
                            THEN ns.StartingSeqNo
                        ELSE ns.NextSeqNo + 1
                    END,

            Priority =
            CASE 
                ------------------------------------------------------------------
                -- CASE 1: Location ✔, FY ✔
                ------------------------------------------------------------------
                WHEN @LocationId IS NOT NULL AND @FinancialYear IS NOT NULL 
                     AND nsm.Ref_LocationId = @LocationId 
                     AND ns.FinancialYear = @FinancialYear THEN 1

                WHEN @LocationId IS NOT NULL AND @FinancialYear IS NOT NULL 
                     AND nsm.Ref_LocationId = @LocationId 
                     AND ns.FinancialYear IS NULL THEN 2

                WHEN @LocationId IS NOT NULL AND @FinancialYear IS NOT NULL 
                     AND nsm.Ref_LocationId = 0 
                     AND ns.FinancialYear = @FinancialYear THEN 3

                WHEN @LocationId IS NOT NULL AND @FinancialYear IS NOT NULL 
                     AND nsm.Ref_LocationId = 0 
                     AND ns.FinancialYear IS NULL THEN 4

                ------------------------------------------------------------------
                -- CASE 2: Location ❌, FY ✔
                ------------------------------------------------------------------
                WHEN @LocationId IS NULL AND @FinancialYear IS NOT NULL 
                     AND nsm.Ref_LocationId = 0 
                     AND ns.FinancialYear = @FinancialYear THEN 1

                WHEN @LocationId IS NULL AND @FinancialYear IS NOT NULL 
                     AND nsm.Ref_LocationId = 0 
                     AND ns.FinancialYear IS NULL THEN 2

                ------------------------------------------------------------------
                -- CASE 3: Location ✔, FY ❌
                ------------------------------------------------------------------
                WHEN @LocationId IS NOT NULL AND @FinancialYear IS NULL 
                     AND nsm.Ref_LocationId = @LocationId 
                     AND ns.FinancialYear IS NULL THEN 1

                WHEN @LocationId IS NOT NULL AND @FinancialYear IS NULL 
                     AND nsm.Ref_LocationId = 0 
                     AND ns.FinancialYear IS NULL THEN 2

                ------------------------------------------------------------------
                -- CASE 4: Location ❌, FY ❌
                ------------------------------------------------------------------
                WHEN @LocationId IS NULL AND @FinancialYear IS NULL 
                     AND nsm.Ref_LocationId = 0 
                     AND ns.FinancialYear IS NULL THEN 1

                ELSE 99 -- invalid combinations (ignored)
            END

        FROM dbo.NumberSeries ns
        INNER JOIN dbo.NumberSeriesMasters nsm 
            ON ns.NumberSeriesMasterId = nsm.NumberSeriesMasterId

        WHERE ns.FieldName = @FieldName
            AND ns.IsActive = 1
            AND nsm.Ref_CompanyId = @CompanyId
    )

    SELECT TOP 1
        @PreText = PreText,
        @PostText = PostText,
        @DisplayFormat = DisplayFormat,
        @Padding = Padding,
        @SeqNo = SeqNo,
		@NumberSeriesId = NumberSeriesId
    FROM CandidateSeries
    WHERE Priority < 99
    ORDER BY Priority ASC, NumberSeriesId DESC;

    IF @SeqNo IS NULL
    BEGIN
        RAISERROR('NumberSeries not found for Field=%s', 16, 1, @FieldName);
        RETURN;
    END

    SET @NextCode = dbo.fn_FormatNumberCode(
                        @PreText,
                        @PostText,
                        @SeqNo,
                        @DisplayFormat,
                        @Padding
                    );

    SELECT @NextCode AS NextCode, @NumberSeriesId AS NumberSeriesId;
END
GO
