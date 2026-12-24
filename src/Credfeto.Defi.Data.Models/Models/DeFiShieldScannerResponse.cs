using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Credfeto.Defi.Data.Models.Models;

[DebuggerDisplay("data={Data} errors={Errors}")]
public sealed record DeFiShieldScannerResponse
{
    [JsonPropertyName("data")]
    public DeFiShieldScannerData? Data { get; init; }

    [JsonPropertyName("errors")]
    public IReadOnlyList<DeFiShieldGraphQlError>? Errors { get; init; }
}
