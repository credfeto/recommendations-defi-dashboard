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
