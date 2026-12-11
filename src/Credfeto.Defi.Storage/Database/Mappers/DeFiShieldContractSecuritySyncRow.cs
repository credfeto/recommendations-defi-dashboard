using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Credfeto.Defi.Storage.Database.Mappers;

[DebuggerDisplay("{Chain}/{Address} riskLevel={RiskLevel}")]
[SuppressMessage(
    category: "Microsoft.Performance",
    checkId: "CA1812:AvoidUninstantiatedInternalClasses",
    Justification = "Instantiated in ContractSecurityCacheService"
)]
internal sealed record DeFiShieldContractSecuritySyncRow(
    string Chain,
    string Address,
    string? RiskLevel,
    int? IssueCount,
    int? HighRiskIssueCount,
    int? MediumRiskIssueCount
);
