
ALTER   FUNCTION [dbo].[fn_FormatNumberCode]
(
      @PreText        NVARCHAR(20),
      @PostText       NVARCHAR(20),
      @SeqNo          INT,
      @DisplayFormat  NVARCHAR(50),  -- e.g. 'PreText/PostText/Seq', 'Seq-PostText-PreText'
      @Padding        INT
)
RETURNS NVARCHAR(200)
AS
BEGIN
    ----------------------------------------------------------------------
    -- Normalize inputs
    ----------------------------------------------------------------------
    DECLARE
        @Pre            NVARCHAR(20)  = NULLIF(LTRIM(RTRIM(@PreText)), ''),
        @Post           NVARCHAR(20)  = NULLIF(LTRIM(RTRIM(@PostText)), ''),
        @SeqText        NVARCHAR(50),
        @RequiredPadding INT,
        @Sep            NCHAR(1)      = NULL,
        @posPre         INT,
        @posPost        INT,
        @posSeq         INT,
        @t1             NVARCHAR(10),
        @t2             NVARCHAR(10),
        @t3             NVARCHAR(10),
        @Code           NVARCHAR(200) = N'';

    IF @SeqNo IS NULL
        RETURN NULL;

    ----------------------------------------------------------------------
    -- 1) Pad sequence number
    ----------------------------------------------------------------------
    SET @RequiredPadding =
        CASE
            WHEN LEN(@SeqNo) > @Padding THEN LEN(@SeqNo)
            ELSE @Padding
        END;

    SET @SeqText =
        RIGHT(
            REPLICATE('0', @RequiredPadding) + CAST(@SeqNo AS VARCHAR(20)),
            @RequiredPadding
        );

    ----------------------------------------------------------------------
    -- 2) Detect separator from @DisplayFormat
    ----------------------------------------------------------------------
    IF @DisplayFormat LIKE '%/%' SET @Sep = N'/';
    ELSE IF @DisplayFormat LIKE '%-%' SET @Sep = N'-';

    ----------------------------------------------------------------------
    -- 3) Determine order of tokens (Pre / Post / Seq),
    --    same approach as fn_DecodeNumberSeq
    ----------------------------------------------------------------------
    SET @posPre  = CHARINDEX('PreText',  @DisplayFormat);
    SET @posPost = CHARINDEX('PostText', @DisplayFormat);
    SET @posSeq  = CHARINDEX('Seq',      @DisplayFormat);

    DECLARE @order TABLE (Ord INT IDENTITY(1,1), TokenName NVARCHAR(10));

    INSERT INTO @order (TokenName)
    SELECT TokenName
    FROM (VALUES ('Pre',  @posPre),
                 ('Post', @posPost),
                 ('Seq',  @posSeq)) v(TokenName, Pos)
    WHERE Pos > 0                 -- only tokens actually present
    ORDER BY Pos;

    SELECT
        @t1 = MAX(CASE WHEN Ord = 1 THEN TokenName END),
        @t2 = MAX(CASE WHEN Ord = 2 THEN TokenName END),
        @t3 = MAX(CASE WHEN Ord = 3 THEN TokenName END)
    FROM @order;

    ----------------------------------------------------------------------
    -- 4) Build list of non-empty segments in that token order.
    --    Skip Pre/Post when NULL or empty; always include Seq.
    ----------------------------------------------------------------------
    DECLARE @segments TABLE (SegOrd INT IDENTITY(1,1), Val NVARCHAR(200));

    DECLARE @k   INT = 1;
    DECLARE @tok NVARCHAR(10);

    WHILE @k <= 3
    BEGIN
        SET @tok =
            CASE @k
                WHEN 1 THEN @t1
                WHEN 2 THEN @t2
                WHEN 3 THEN @t3
            END;

        IF @tok = N'Pre' AND @Pre IS NOT NULL
        BEGIN
            INSERT INTO @segments (Val) VALUES (@Pre);
        END
        ELSE IF @tok = N'Post' AND @Post IS NOT NULL
        BEGIN
            INSERT INTO @segments (Val) VALUES (@Post);
        END
        ELSE IF @tok = N'Seq'
        BEGIN
            INSERT INTO @segments (Val) VALUES (@SeqText);
        END;

        SET @k = @k + 1;
    END;

    ----------------------------------------------------------------------
    -- 5) Join segments with separator (no extra leading/trailing sep)
    ----------------------------------------------------------------------
    DECLARE
        @segCount INT = (SELECT COUNT(*) FROM @segments),
        @iSeg     INT = 1,
        @val      NVARCHAR(200);

    -- If for some reason no segments got added, fall back to sequence text
    IF @segCount = 0
        RETURN @SeqText;

    WHILE @iSeg <= @segCount
    BEGIN
        SELECT @val = Val
        FROM @segments
        WHERE SegOrd = @iSeg;

        IF @iSeg > 1 AND @Sep IS NOT NULL
            SET @Code = @Code + @Sep;

        SET @Code = @Code + @val;

        SET @iSeg = @iSeg + 1;
    END;

    RETURN @Code;
END;
GO