using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Credfeto.Defi.Data.Models.Models;

[DebuggerDisplay("{Message}")]
public sealed record DeFiShieldGraphQlError
{
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}
