using System.Net.Http;

namespace Credfeto.Defi.ApiClients.DeFiShield;

public static class DeFiShieldHttpClientConfiguration
{
    public const string API_KEY_HEADER = "X-Api-Key";

    public static void Configure(HttpClient client, DeFiShieldOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.ApiKey))
        {
            client.DefaultRequestHeaders.Add(name: API_KEY_HEADER, value: options.ApiKey);
        }
    }
}
