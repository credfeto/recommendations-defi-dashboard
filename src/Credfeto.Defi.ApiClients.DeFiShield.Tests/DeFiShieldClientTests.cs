using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Credfeto.Defi.Data.Models.Models;
using FunFair.Test.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Credfeto.Defi.ApiClients.DeFiShield.Tests;

public sealed class DeFiShieldClientTests : TestBase
{
    private const string USDC = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

    private const string USDT = "0xdac17f958d2ee523a2206206994597c13d831ec7";

    private const string MEDIUM_RISK_JSON =
        """{"data":{"scannerProject":{"stats":{"low":2,"medium":1,"high":0,"critical":0,"total":3,"scammed":false}}}}""";

    private static DeFiShieldClient CreateClient(HttpClient httpClient, string apiKey = "test-key")
    {
        IHttpClientFactory factory = GetSubstitute<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(httpClient);
        ILogger<DeFiShieldClient> logger = GetSubstitute<ILogger<DeFiShieldClient>>();

        return new DeFiShieldClient(
            httpClientFactory: factory,
            options: Options.Create(new DeFiShieldOptions { ApiKey = apiKey }),
            logger: logger
        );
    }

    [Fact]
    public async Task FetchContractSecurityAsync_UnknownChain_ReturnsEmptyMapAsync()
    {
        using FakeHttpHandler handler = new(statusCode: HttpStatusCode.OK, json: MEDIUM_RISK_JSON);
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: "UnknownChain",
            addresses: [USDC],
            cancellationToken: this.CancellationToken()
        );

        Assert.Empty(result);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task FetchContractSecurityAsync_EmptyAddresses_ReturnsEmptyMapAsync()
    {
        using FakeHttpHandler handler = new(statusCode: HttpStatusCode.OK, json: MEDIUM_RISK_JSON);
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: "Ethereum",
            addresses: [],
            cancellationToken: this.CancellationToken()
        );

        Assert.Empty(result);
        Assert.Equal(0, handler.RequestCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task FetchContractSecurityAsync_NoApiKey_MakesNoRequestsAsync(string apiKey)
    {
        using FakeHttpHandler handler = new(statusCode: HttpStatusCode.OK, json: MEDIUM_RISK_JSON);
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient: httpClient, apiKey: apiKey);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: "Ethereum",
            addresses: [USDC],
            cancellationToken: this.CancellationToken()
        );

        Assert.Empty(result);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task FetchContractSecurityAsync_Success_ReturnsParsedDataAsync()
    {
        using FakeHttpHandler handler = new(statusCode: HttpStatusCode.OK, json: MEDIUM_RISK_JSON);
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: "Ethereum",
            addresses: ["0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48"],
            cancellationToken: this.CancellationToken()
        );

        DeFiShieldResult info = Assert.Single(result).Value;
        Assert.Equal(expected: "Medium", actual: info.RiskLevel);
        Assert.Equal(expected: 3, actual: info.IssueCount);
        Assert.Equal(expected: 0, actual: info.HighRiskIssueCount);
        Assert.Equal(expected: 1, actual: info.MediumRiskIssueCount);
        Assert.Equal(expected: USDC, actual: Assert.Single(result.Keys));
    }

    [Theory]
    [InlineData("Ethereum", 1)]
    [InlineData("BSC", 2)]
    [InlineData("Polygon", 3)]
    [InlineData("ethereum", 1)]
    public async Task FetchContractSecurityAsync_SupportedChain_PostsQueryWithChainIdAsync(string chain, int chainId)
    {
        using FakeHttpHandler handler = new(statusCode: HttpStatusCode.OK, json: MEDIUM_RISK_JSON);
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: chain,
            addresses: ["0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48"],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Equal(expected: new Uri("https://public-api.de.fi/graphql"), actual: Assert.Single(handler.RequestUris));
        Assert.Equal(expected: HttpMethod.Post, actual: Assert.Single(handler.RequestMethods));

        using JsonDocument body = JsonDocument.Parse(Assert.Single(handler.RequestBodies) ?? "{}");
        Assert.Contains(
            expectedSubstring: "scannerProject",
            actualString: body.RootElement.GetProperty("query").GetString(),
            comparisonType: StringComparison.Ordinal
        );
        JsonElement variables = body.RootElement.GetProperty("variables");
        Assert.Equal(expected: USDC, actual: variables.GetProperty("address").GetString());
        Assert.Equal(expected: chainId, actual: variables.GetProperty("chainId").GetInt32());
    }

    [Theory]
    [InlineData("""{"low":0,"medium":0,"high":0,"critical":0,"total":0,"scammed":false}""", "Low", 0, 0)]
    [InlineData("""{"low":3,"medium":0,"high":0,"critical":0,"total":3}""", "Low", 0, 0)]
    [InlineData("""{"medium":2,"total":2}""", "Medium", 0, 2)]
    [InlineData("""{"medium":1,"high":1,"total":2}""", "High", 1, 1)]
    [InlineData("""{"critical":1,"high":2,"total":3}""", "High", 3, 0)]
    [InlineData("""{"total":0,"scammed":true}""", "High", 0, 0)]
    public async Task FetchContractSecurityAsync_Stats_MapToRiskLevelAsync(
        string stats,
        string expectedLevel,
        int expectedHigh,
        int expectedMedium
    )
    {
        string json = "{\"data\":{\"scannerProject\":{\"stats\":" + stats + "}}}";
        using FakeHttpHandler handler = new(statusCode: HttpStatusCode.OK, json: json);
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: "Ethereum",
            addresses: [USDC],
            cancellationToken: this.CancellationToken()
        );

        DeFiShieldResult info = result[USDC];
        Assert.Equal(expected: expectedLevel, actual: info.RiskLevel);
        Assert.Equal(expected: expectedHigh, actual: info.HighRiskIssueCount);
        Assert.Equal(expected: expectedMedium, actual: info.MediumRiskIssueCount);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("""{"data":null}""")]
    [InlineData("""{"data":{"scannerProject":null}}""")]
    [InlineData("""{"data":{"scannerProject":{"stats":null}}}""")]
    [InlineData("""{"data":null,"errors":[{"message":"Project not found"}]}""")]
    [InlineData(
        """{"data":{"scannerProject":{"stats":{"total":1,"medium":1}}},"errors":[{"message":"partial failure"}]}"""
    )]
    public async Task FetchContractSecurityAsync_NoUsableData_OmitsAddressAsync(string json)
    {
        using FakeHttpHandler handler = new(statusCode: HttpStatusCode.OK, json: json);
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: "Ethereum",
            addresses: [USDC],
            cancellationToken: this.CancellationToken()
        );

        Assert.Empty(result);
        Assert.Equal(1, handler.RequestCount);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task FetchContractSecurityAsync_NonOkStatus_OmitsAddressAsync(HttpStatusCode statusCode)
    {
        using FakeHttpHandler handler = new(statusCode: statusCode, json: MEDIUM_RISK_JSON);
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: "Ethereum",
            addresses: [USDC],
            cancellationToken: this.CancellationToken()
        );

        Assert.Empty(result);
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task FetchContractSecurityAsync_MalformedJson_OmitsAddressAndContinuesAsync()
    {
        using FakeHttpHandler handler = new((HttpStatusCode.OK, "not json"), (HttpStatusCode.OK, MEDIUM_RISK_JSON));
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: "Ethereum",
            addresses: [USDC, USDT],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Contains(USDT, result.Keys);
    }

    [Fact]
    public async Task FetchContractSecurityAsync_OneAddressFails_StillReturnsTheOtherAsync()
    {
        using FakeHttpHandler handler = new(
            (HttpStatusCode.TooManyRequests, null),
            (HttpStatusCode.OK, MEDIUM_RISK_JSON)
        );
        using HttpClient httpClient = new(handler);

        DeFiShieldClient client = CreateClient(httpClient);

        IReadOnlyDictionary<string, DeFiShieldResult> result = await client.FetchContractSecurityAsync(
            chain: "Ethereum",
            addresses: [USDC, USDT],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Contains(USDT, result.Keys);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task FetchContractSecurityAsync_CancelledToken_PropagatesAndStopsRatherThanContinuingAsync()
    {
        using FakeHttpHandler handler = new(
            (HttpStatusCode.OK, MEDIUM_RISK_JSON),
            (HttpStatusCode.OK, MEDIUM_RISK_JSON)
        );
        using HttpClient httpClient = new(handler);
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        DeFiShieldClient client = CreateClient(httpClient);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client
                .FetchContractSecurityAsync(chain: "Ethereum", addresses: [USDC, USDT], cancellationToken: cts.Token)
                .AsTask()
        );

        Assert.True(handler.RequestCount < 2, "should not have attempted the second address after cancellation");
    }

    private sealed class FakeHttpHandler : HttpMessageHandler
    {
        private readonly List<string?> _requestBodies = [];
        private readonly List<HttpMethod> _requestMethods = [];
        private readonly List<Uri?> _requestUris = [];
        private readonly Queue<(HttpStatusCode StatusCode, string? Json)> _responses;

        public FakeHttpHandler(HttpStatusCode statusCode, string? json)
            : this([(statusCode, json)]) { }

        public FakeHttpHandler(params (HttpStatusCode StatusCode, string? Json)[] responses)
        {
            this._responses = new(responses);
        }

        public int RequestCount => this._requestUris.Count;

        public IReadOnlyList<Uri?> RequestUris => this._requestUris;

        public IReadOnlyList<HttpMethod> RequestMethods => this._requestMethods;

        public IReadOnlyList<string?> RequestBodies => this._requestBodies;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            this._requestUris.Add(request.RequestUri);
            this._requestMethods.Add(request.Method);
            this._requestBodies.Add(
                request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)
            );

            (HttpStatusCode statusCode, string? json) = this._responses.Dequeue();

            HttpResponseMessage response = new(statusCode);

            if (json is not null)
            {
                response.Content = new StringContent(json, Encoding.UTF8, mediaType: "application/json");
            }

            return response;
        }
    }
}
