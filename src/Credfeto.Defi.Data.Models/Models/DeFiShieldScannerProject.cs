using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Credfeto.Defi.Data.Models.Models;

[DebuggerDisplay("stats={Stats}")]
public sealed record DeFiShieldScannerProject
{
    [JsonPropertyName("stats")]
    public DeFiShieldScannerStats? Stats { get; init; }
}
