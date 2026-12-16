using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Credfeto.Defi.ApiClients.DeFiShield.Interfaces;
using Credfeto.Defi.ApiClients.DeFiShield.LoggingExtensions;
using Credfeto.Defi.Data.Models.Json;
using Credfeto.Defi.Data.Models.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Credfeto.Defi.ApiClients.DeFiShield;

public sealed class DeFiShieldClient : IDeFiShieldClient
{
    private const string DEFI_SHIELD_ENDPOINT = "https://public-api.de.fi/graphql";

    // De.Fi does not publish the scannerProject schema; these fields follow its older examples and need confirming
    // against the live schema once an API key is available.
    private const string SCANNER_PROJECT_QUERY =
        "query ScannerProject($address: String!, $chainId: Int!) { scannerProject(where: { address: $address, chainId: $chainId }) { stats { low medium high critical total scammed } } }";

    private static readonly Uri EndpointUri = new(DEFI_SHIELD_ENDPOINT);

    // De.Fi numbers chains itself rather than by EVM chain id; only these ids are confirmed by its docs. Add the
    // others from a `chains { id name }` query rather than guessing them.
    private static readonly FrozenDictionary<string, int> ChainNameToId = new Dictionary<string, int>(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["Ethereum"] = 1,
        ["BSC"] = 2,
        ["Polygon"] = 3,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<DeFiShieldClient> _logger;
    private readonly DeFiShieldOptions _options;

    public DeFiShieldClient(
        IHttpClientFactory httpClientFactory,
        IOptions<DeFiShieldOptions> options,
        ILogger<DeFiShieldClient> logger
    )
    {
        this._httpClientFactory = httpClientFactory;
        this._options = options.Value;
        this._logger = logger;
    }

    public async ValueTask<IReadOnlyDictionary<string, DeFiShieldResult>> FetchContractSecurityAsync(
        string chain,
        IReadOnlyList<string> addresses,
        CancellationToken cancellationToken
    )
    {
        Dictionary<string, DeFiShieldResult> result = [with(StringComparer.OrdinalIgnoreCase)];

        // De.Fi rejects every request without a key, so skip the calls entirely when none is configured.
        if (
            string.IsNullOrWhiteSpace(this._options.ApiKey)
            || !ChainNameToId.TryGetValue(key: chain, out int chainId)
            || addresses.Count == 0
        )
        {
            return result;
        }

        using HttpClient client = this._httpClientFactory.CreateClient(nameof(DeFiShieldClient));

        // Sequential on purpose: scannerProject is limited to 20 requests a minute and each one costs credits.
        foreach (string address in addresses)
        {
            string lowered = address.ToLowerInvariant();

            try
            {
                DeFiShieldResult? security = await this.FetchOneAsync(
                    client: client,
                    chain: chain,
                    chainId: chainId,
                    address: lowered,
                    cancellationToken: cancellationToken
                );

                if (security is not null)
                {
                    result[lowered] = security;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Omit an address whose lookup fails rather than failing the whole call.
                this._logger.FetchContractSecurityFailed(chain: chain, address: lowered, exception: ex);
            }
        }

        return result;
    }

    private async ValueTask<DeFiShieldResult?> FetchOneAsync(
        HttpClient client,
        string chain,
        int chainId,
        string address,
        CancellationToken cancellationToken
    )
    {
        DeFiShieldScannerRequest request = new()
        {
            Query = SCANNER_PROJECT_QUERY,
            Variables = new DeFiShieldScannerVariables { Address = address, ChainId = chainId },
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync(
            requestUri: EndpointUri,
            value: request,
            jsonTypeInfo: AppJsonContext.Default.DeFiShieldScannerRequest,
            cancellationToken: cancellationToken
        );

        if (response.StatusCode != HttpStatusCode.OK)
        {
            this._logger.FetchContractSecurityUnavailable(
                chain: chain,
                address: address,
                statusCode: response.StatusCode
            );

            return null;
        }

        DeFiShieldScannerResponse? body = await response.Content.ReadFromJsonAsync(
            jsonTypeInfo: AppJsonContext.Default.DeFiShieldScannerResponse,
            cancellationToken: cancellationToken
        );

        return this.ToResult(chain: chain, address: address, body: body);
    }

    private DeFiShieldResult? ToResult(string chain, string address, DeFiShieldScannerResponse? body)
    {
        if (body is null)
        {
            return null;
        }

        // GraphQL reports failures in the body with a 200 status, so a partial answer is not trusted.
        if (body.Errors is { Count: > 0 } errors)
        {
            this._logger.FetchContractSecurityErrors(
                chain: chain,
                address: address,
                errors: string.Join(separator: "; ", values: errors.Select(e => e.Message))
            );

            return null;
        }

        DeFiShieldScannerStats? stats = body.Data?.ScannerProject?.Stats;

        if (stats is null)
        {
            return null;
        }

        int highCount = (stats.High ?? 0) + (stats.Critical ?? 0);
        int mediumCount = stats.Medium ?? 0;

        return new DeFiShieldResult
        {
            RiskLevel = ToRiskLevel(scammed: stats.Scammed is true, highCount: highCount, mediumCount: mediumCount),
            IssueCount = stats.Total,
            HighRiskIssueCount = highCount,
            MediumRiskIssueCount = mediumCount,
        };
    }

    private static string ToRiskLevel(bool scammed, int highCount, int mediumCount)
    {
        if (scammed || highCount > 0)
        {
            return "High";
        }

        return mediumCount > 0 ? "Medium" : "Low";
    }
}
