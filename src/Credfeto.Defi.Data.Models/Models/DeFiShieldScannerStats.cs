using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Credfeto.Defi.Data.Models.Models;

[DebuggerDisplay("total={Total} critical={Critical} high={High} medium={Medium} low={Low} scammed={Scammed}")]
public sealed record DeFiShieldScannerStats
{
    [JsonPropertyName("low")]
    public int? Low { get; init; }

    [JsonPropertyName("medium")]
    public int? Medium { get; init; }

    [JsonPropertyName("high")]
    public int? High { get; init; }

    [JsonPropertyName("critical")]
    public int? Critical { get; init; }

    [JsonPropertyName("total")]
    public int? Total { get; init; }

    [JsonPropertyName("scammed")]
    public bool? Scammed { get; init; }
}
