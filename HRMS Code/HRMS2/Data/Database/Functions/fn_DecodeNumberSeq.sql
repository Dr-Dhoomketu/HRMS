﻿CREATE OR ALTER FUNCTION dbo.fn_DecodeNumberSeq
(
      @GeneratedCode NVARCHAR(200),
      @PreText       NVARCHAR(20),
      @PostText      NVARCHAR(20),
      @DisplayFormat NVARCHAR(50)   -- e.g. 'PreText/PostText/Seq', 'Seq-PostText-PreText', etc.
)
RETURNS INT
AS
BEGIN
    ----------------------------------------------------------------------
    -- Normalize inputs
    ----------------------------------------------------------------------
    DECLARE
        @Pre        NVARCHAR(20) = NULLIF(LTRIM(RTRIM(@PreText)), ''),
        @Post       NVARCHAR(20) = NULLIF(LTRIM(RTRIM(@PostText)), ''),
        @Sep        NCHAR(1) = NULL,
        @posPre     INT,
        @posPost    INT,
        @posSeq     INT,
        @t1         NVARCHAR(10),
        @t2         NVARCHAR(10),
        @t3         NVARCHAR(10),
        @p1         NVARCHAR(200) = NULL,
        @p2         NVARCHAR(200) = NULL,
        @p3         NVARCHAR(200) = NULL,
        @segCount   INT = 0,
        @segIdx     INT = 0,
        @seqSegIdx  INT = NULL,
        @seqSegment NVARCHAR(200),
        @Clean      NVARCHAR(200),
        @Digits     NVARCHAR(50) = N'',
        @i          INT,
        @len        INT,
        @ch         NCHAR(1);

    ----------------------------------------------------------------------
    -- 1) Detect separator
    ----------------------------------------------------------------------
    IF @DisplayFormat LIKE '%/%' SET @Sep = N'/';
    ELSE IF @DisplayFormat LIKE '%-%' SET @Sep = N'-';
    ELSE
    BEGIN
        IF @GeneratedCode LIKE '%/%' SET @Sep = N'/';
        ELSE IF @GeneratedCode LIKE '%-%' SET @Sep = N'-';
    END;

    -- If we still don't have a separator, treat whole code as the seq
    IF @Sep IS NULL
    BEGIN
        SET @Clean = REPLACE(LTRIM(RTRIM(@GeneratedCode)), N' ', N'');
        SET @Clean = REPLACE(@Clean, CHAR(9), N'');
        SET @Clean = REPLACE(@Clean, CHAR(10), N'');
        SET @Clean = REPLACE(@Clean, CHAR(13), N'');

        SET @len = LEN(@Clean);
        SET @i   = 1;

        WHILE @i <= @len
        BEGIN
            SET @ch = SUBSTRING(@Clean, @i, 1);
            IF @ch LIKE N'[0-9]' SET @Digits = @Digits + @ch;
            SET @i += 1;
        END;

        RETURN TRY_CAST(NULLIF(@Digits, N'') AS INT);
    END;

    ----------------------------------------------------------------------
    -- 2) Determine order of tokens in @DisplayFormat
    --    (Pre vs Post vs Seq; works for all 6 formats)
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
    ORDER BY Pos;

    SELECT
        @t1 = MAX(CASE WHEN Ord = 1 THEN TokenName END),
        @t2 = MAX(CASE WHEN Ord = 2 THEN TokenName END),
        @t3 = MAX(CASE WHEN Ord = 3 THEN TokenName END)
    FROM @order;

    ----------------------------------------------------------------------
    -- 3) Split @GeneratedCode into up to 3 segments by separator
    ----------------------------------------------------------------------
    DECLARE @s1 INT, @s2 INT, @rest NVARCHAR(200);

    SET @GeneratedCode = LTRIM(RTRIM(@GeneratedCode));
    SET @s1 = CHARINDEX(@Sep, @GeneratedCode);

    IF @s1 > 0
    BEGIN
        SET @p1 = LTRIM(RTRIM(SUBSTRING(@GeneratedCode, 1, @s1 - 1)));
        SET @rest = SUBSTRING(@GeneratedCode, @s1 + 1, 200);
        SET @s2 = CHARINDEX(@Sep, @rest);

        IF @s2 > 0
        BEGIN
            SET @p2 = LTRIM(RTRIM(SUBSTRING(@rest, 1, @s2 - 1)));
            SET @p3 = LTRIM(RTRIM(SUBSTRING(@rest, @s2 + 1, 200)));
        END
        ELSE
        BEGIN
            SET @p2 = LTRIM(RTRIM(@rest));
        END
    END
    ELSE
    BEGIN
        -- No separator found; whole string is one segment
        SET @p1 = @GeneratedCode;
    END;

    -- Count non-empty segments
    IF @p1 IS NOT NULL AND @p1 <> N'' SET @segCount += 1;
    IF @p2 IS NOT NULL AND @p2 <> N'' SET @segCount += 1;
    IF @p3 IS NOT NULL AND @p3 <> N'' SET @segCount += 1;

    ----------------------------------------------------------------------
    -- 4) Compute which segment index corresponds to Seq
    --    We simulate how the string was built from tokens,
    --    skipping Pre/Post when they are NULL/empty.
    ----------------------------------------------------------------------
    SET @segIdx = 0;
    SET @seqSegIdx = NULL;

    DECLARE @k INT = 1;
    DECLARE @tok NVARCHAR(10);

    WHILE @k <= 3
    BEGIN
        SET @tok = CASE @k WHEN 1 THEN @t1 WHEN 2 THEN @t2 ELSE @t3 END;

        IF @tok = N'Pre' AND @Pre IS NOT NULL
        BEGIN
            SET @segIdx = @segIdx + 1;
        END
        ELSE IF @tok = N'Post' AND @Post IS NOT NULL
        BEGIN
            SET @segIdx = @segIdx + 1;
        END
        ELSE IF @tok = N'Seq'
        BEGIN
            SET @segIdx = @segIdx + 1;
            SET @seqSegIdx = @segIdx;
        END;

        SET @k = @k + 1;
    END;

    -- Safety: if somehow no seq index resolved, assume last segment
    IF @seqSegIdx IS NULL
        SET @seqSegIdx = @segCount;

    ----------------------------------------------------------------------
    -- 5) Pick the segment that should contain the sequence
    ----------------------------------------------------------------------
    IF @seqSegIdx = 1 SET @seqSegment = @p1;
    ELSE IF @seqSegIdx = 2 SET @seqSegment = @p2;
    ELSE IF @seqSegIdx = 3 SET @seqSegment = @p3;
    ELSE
        SET @seqSegment = @GeneratedCode; -- extreme fallback

    -- If still null, nothing to do
    IF @seqSegment IS NULL
        RETURN NULL;

    ----------------------------------------------------------------------
    -- 6) Clean whitespace and extract only digits from @seqSegment
    ----------------------------------------------------------------------
    SET @Clean = REPLACE(@seqSegment, N' ', N'');
    SET @Clean = REPLACE(@Clean, CHAR(9), N'');   -- TAB
    SET @Clean = REPLACE(@Clean, CHAR(10), N'');  -- LF
    SET @Clean = REPLACE(@Clean, CHAR(13), N'');  -- CR

    SET @len = LEN(@Clean);
    SET @i   = 1;

    WHILE @i <= @len
    BEGIN
        SET @ch = SUBSTRING(@Clean, @i, 1);
        IF @ch LIKE N'[0-9]'
            SET @Digits = @Digits + @ch;
        SET @i += 1;
    END;

    RETURN TRY_CAST(NULLIF(@Digits, N'') AS INT);
END;
GO