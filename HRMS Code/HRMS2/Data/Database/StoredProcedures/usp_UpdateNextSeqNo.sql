USE [New_HRMS_MVC]
GO
/****** Object:  StoredProcedure [dbo].[usp_UpdateNextSeqNo]    Script Date: 24-04-2026 16:00:53 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
ALTER PROCEDURE [dbo].[usp_UpdateNextSeqNo]
(
    @NumberSeriesId INT,
    @GeneratedCode  NVARCHAR(200) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE 
        @SeqNo INT,
        @PreText NVARCHAR(20),
        @PostText NVARCHAR(20),
        @DisplayFormat NVARCHAR(50);

    SELECT 
        @PreText = PreText,
        @PostText = PostText,
        @DisplayFormat = DisplayFormat,
        @SeqNo = CASE 
                    WHEN NextSeqNo IS NULL OR NextSeqNo = 0
                        THEN StartingSeqNo
                    ELSE NextSeqNo + 1
                 END
    FROM NumberSeries
    WHERE NumberSeriesId = @NumberSeriesId;

    IF @SeqNo IS NULL
    BEGIN
        RAISERROR('NumberSeries not found for Id=%d', 16, 1, @NumberSeriesId);
        RETURN;
    END

    IF @GeneratedCode IS NOT NULL AND LTRIM(RTRIM(@GeneratedCode)) <> ''
    BEGIN
        DECLARE @DecodedSeq INT =
            dbo.fn_DecodeNumberSeq(@GeneratedCode, @PreText, @PostText, @DisplayFormat);

        IF @DecodedSeq IS NOT NULL
            SET @SeqNo = @DecodedSeq;
    END
    UPDATE NumberSeries
    SET NextSeqNo = @SeqNo
    WHERE NumberSeriesId = @NumberSeriesId;
END
GO
