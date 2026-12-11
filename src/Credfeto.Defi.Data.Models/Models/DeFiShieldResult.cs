using System.Diagnostics;

namespace Credfeto.Defi.Data.Models.Models;

[DebuggerDisplay("riskLevel={RiskLevel} issues={IssueCount}")]
public sealed record DeFiShieldResult
{
    public string? RiskLevel { get; init; }

    public int? IssueCount { get; init; }

    public int? HighRiskIssueCount { get; init; }

    public int? MediumRiskIssueCount { get; init; }
}
