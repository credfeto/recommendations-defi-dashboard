using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Credfeto.Defi.Data.Models.Models;

[DebuggerDisplay("scannerProject={ScannerProject}")]
public sealed record DeFiShieldScannerData
{
    [JsonPropertyName("scannerProject")]
    public DeFiShieldScannerProject? ScannerProject { get; init; }
}
