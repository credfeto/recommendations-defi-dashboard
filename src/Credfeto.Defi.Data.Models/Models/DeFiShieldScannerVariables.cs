using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Credfeto.Defi.Data.Models.Models;

[DebuggerDisplay("chainId={ChainId} address={Address}")]
public sealed record DeFiShieldScannerVariables
{
    [JsonPropertyName("address")]
    public required string Address { get; init; }

    [JsonPropertyName("chainId")]
    public required int ChainId { get; init; }
}
