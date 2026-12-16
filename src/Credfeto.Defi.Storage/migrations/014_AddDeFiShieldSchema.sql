IF
  NOT EXISTS (
    SELECT 1 FROM [sys].[schemas]
    WHERE [name] = N'DeFiShield'
  )
  BEGIN
    EXEC ('CREATE SCHEMA [DeFiShield]');
  END;
GO

IF OBJECT_ID(N'[DeFiShield].[ContractSecurity]', N'U') IS NULL
  BEGIN
    CREATE TABLE [DeFiShield].[ContractSecurity]
    (
      [Chain] NVARCHAR(100) NOT NULL,
      [Address] NVARCHAR(100) NOT NULL,
      [RiskLevel] NVARCHAR(20) NULL,
      [IssueCount] INT NULL,
      [HighRiskIssueCount] INT NULL,
      [MediumRiskIssueCount] INT NULL,
      [DateCreated] DATETIMEOFFSET NOT NULL,
      [DateUpdated] DATETIMEOFFSET NOT NULL,
      [DataDate] DATETIMEOFFSET NULL,
      CONSTRAINT [PK_DeFiShield_ContractSecurity] PRIMARY KEY ([Chain], [Address])
    );
  END;
GO

IF
  EXISTS (
    SELECT 1 FROM [sys].[types]
    WHERE [schema_id] = SCHEMA_ID(N'DeFiShield') AND [name] = N'ContractSecurityRow'
  )
  BEGIN
    DROP TYPE [DeFiShield].[ContractSecurityRow];
  END;
GO

CREATE TYPE [DeFiShield].[ContractSecurityRow] AS TABLE
(
  [Chain] NVARCHAR(100) NOT NULL,
  [Address] NVARCHAR(100) NOT NULL,
  [RiskLevel] NVARCHAR(20) NULL,
  [IssueCount] INT NULL,
  [HighRiskIssueCount] INT NULL,
  [MediumRiskIssueCount] INT NULL
);
GO

CREATE OR ALTER PROCEDURE [DeFiShield].[ContractSecurity_Sync]
  @Rows [DeFiShield].[ContractSecurityRow] READONLY
AS
BEGIN
  SET NOCOUNT ON;

  -- No WHEN NOT MATCHED BY SOURCE / DELETE branch: this is an on-demand per-key cache
  -- (SetDeFiShieldAsync writes one contract at a time), not a bulk snapshot sync - see
  -- the TVP Sync Pattern exception in ai/local/database.instructions.md.
  MERGE [DeFiShield].[ContractSecurity] AS Tgt
  USING @Rows AS Src ON Tgt.[Chain] = Src.[Chain] AND Tgt.[Address] = Src.[Address]
  WHEN MATCHED
    THEN
    UPDATE
      SET
        [RiskLevel] = Src.[RiskLevel],
        [IssueCount] = Src.[IssueCount],
        [HighRiskIssueCount] = Src.[HighRiskIssueCount],
        [MediumRiskIssueCount] = Src.[MediumRiskIssueCount],
        [DateUpdated] = SYSDATETIMEOFFSET()
  WHEN NOT MATCHED BY TARGET
    THEN
    INSERT (
      [Chain],
      [Address],
      [RiskLevel],
      [IssueCount],
      [HighRiskIssueCount],
      [MediumRiskIssueCount],
      [DataDate],
      [DateCreated],
      [DateUpdated]
    )
    VALUES (
      Src.[Chain],
      Src.[Address],
      Src.[RiskLevel],
      Src.[IssueCount],
      Src.[HighRiskIssueCount],
      Src.[MediumRiskIssueCount],
      NULL,
      SYSDATETIMEOFFSET(),
      SYSDATETIMEOFFSET()
    );
END;
GO

CREATE OR ALTER PROCEDURE [DeFiShield].[ContractSecurity_GetByChainAndAddress]
  @Chain NVARCHAR(100),
  @Address NVARCHAR(100)
AS
BEGIN
  SET NOCOUNT ON;

  SELECT
    [Chain],
    [Address],
    [RiskLevel],
    [IssueCount],
    [HighRiskIssueCount],
    [MediumRiskIssueCount],
    [DateCreated],
    [DateUpdated],
    [DataDate]
  FROM [DeFiShield].[ContractSecurity]
  WHERE [Chain] = @Chain
    AND [Address] = @Address;
END;
GO
