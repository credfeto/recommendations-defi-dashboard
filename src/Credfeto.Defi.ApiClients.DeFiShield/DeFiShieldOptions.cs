using System.Diagnostics;

namespace Credfeto.Defi.ApiClients.DeFiShield;

[DebuggerDisplay("HasApiKey={ApiKey.Length > 0}")]
public sealed class DeFiShieldOptions
{
    public string ApiKey { get; set; } = string.Empty;
}
