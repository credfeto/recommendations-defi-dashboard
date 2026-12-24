using System;
using System.Diagnostics;

namespace Credfeto.Defi.Storage.Database.Rows;

[DebuggerDisplay("{Chain}/{Address} riskLevel={RiskLevel}")]
public sealed record DeFiShieldContractSecurityRow(
    string Chain,
    string Address,
    string? RiskLevel,
    int? IssueCount,
    int? HighRiskIssueCount,
    int? MediumRiskIssueCount,
    DateTimeOffset DateCreated,
    DateTimeOffset DateUpdated,
    DateTimeOffset? DataDate
);
