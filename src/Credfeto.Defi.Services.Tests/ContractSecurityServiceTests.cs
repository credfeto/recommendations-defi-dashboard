using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Credfeto.Defi.ApiClients.DeFiShield.Interfaces;
using Credfeto.Defi.ApiClients.GoPlus;
using Credfeto.Defi.ApiClients.HoneypotIs.Interfaces;
using Credfeto.Defi.ApiClients.Webacy.Interfaces;
using Credfeto.Defi.Data.Models.Config;
using Credfeto.Defi.Data.Models.Models;
using Credfeto.Defi.Server.Tests.Common;
using Credfeto.Defi.Storage;
using Credfeto.Defi.Storage.Database.Rows;
using FunFair.Test.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace Credfeto.Defi.Services.Tests;

public sealed class ContractSecurityServiceTests : TestBase
{
    private static readonly DateTimeOffset FixedNow = new(
        year: 2024,
        month: 6,
        day: 1,
        hour: 12,
        minute: 0,
        second: 0,
        offset: TimeSpan.Zero
    );

    private readonly FakeTimeProvider _timeProvider;
    private readonly FakeDatabase _database;
    private readonly ContractSecurityCacheService _cacheService;

    public ContractSecurityServiceTests()
    {
        this._timeProvider = new FakeTimeProvider(startDateTime: FixedNow);
        this._database = new FakeDatabase();
        this._cacheService = new ContractSecurityCacheService(
            database: this._database,
            timeProvider: this._timeProvider
        );
    }

    private static GoPlusTokenSecurityRow BuildRow(
        string chain,
        string address,
        bool? isProxy,
        string? parentAddress = null
    )
    {
        return new GoPlusTokenSecurityRow(
            Chain: chain,
            Address: address,
            ParentAddress: parentAddress,
            IsOpenSource: null,
            IsHoneypot: null,
            IsProxy: isProxy,
            BuyTax: null,
            SellTax: null,
            TransferTax: null,
            CannotBuy: null,
            HoneypotWithSameCreator: null,
            TokenName: null,
            TokenSymbol: null,
            DateCreated: FixedNow - TimeSpan.FromHours(1),
            DateUpdated: FixedNow - TimeSpan.FromHours(1),
            DataDate: null
        );
    }

    private static GoPlusClient CreateGoPlusClient(HttpClient httpClient)
    {
        IHttpClientFactory factory = GetSubstitute<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(httpClient);

        return new GoPlusClient(httpClientFactory: factory, logger: GetSubstitute<ILogger<GoPlusClient>>());
    }

    private static GoPlusClient CreateMultiResponseGoPlusClient(string[] responses)
    {
        using MultiResponseHttpHandler handler = new(responses);
        IHttpClientFactory factory = GetSubstitute<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(handler));

        return new GoPlusClient(httpClientFactory: factory, logger: GetSubstitute<ILogger<GoPlusClient>>());
    }

    private static ProxyResolverService CreateNoOpProxyResolver()
    {
        IHttpClientFactory factory = GetSubstitute<IHttpClientFactory>();

        return new ProxyResolverService(
            rpcConfig: Options.Create(new RpcConfig()),
            httpClientFactory: factory,
            logger: GetSubstitute<ILogger<ProxyResolverService>>()
        );
    }

    private static ProxyResolverService CreateProxyResolverWithRpc(string rpcUrl, string[] rpcResponses)
    {
        using MultiResponseHttpHandler rpcHandler = new(rpcResponses);
        IHttpClientFactory factory = GetSubstitute<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(rpcHandler));

        return new ProxyResolverService(
            rpcConfig: Options.Create(new RpcConfig { Ethereum = rpcUrl }),
            httpClientFactory: factory,
            logger: GetSubstitute<ILogger<ProxyResolverService>>()
        );
    }

    private ContractSecurityService CreateService(
        GoPlusClient goPlusClient,
        ProxyResolverService proxyResolver,
        IHoneypotIsClient? honeypotIsClient = null,
        IWebacyRiskClient? webacyRiskClient = null,
        IDeFiShieldClient? deFiShieldClient = null
    )
    {
        return new ContractSecurityService(
            goPlusClient: goPlusClient,
            honeypotIsClient: honeypotIsClient ?? NoOpHoneypotIsClientFactory.Create(),
            webacyRiskClient: webacyRiskClient ?? NoOpWebacyRiskClientFactory.Create(),
            deFiShieldClient: deFiShieldClient ?? NoOpDeFiShieldClientFactory.Create(),
            cache: this._cacheService,
            proxyResolver: proxyResolver
        );
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_EmptyAddresses_ReturnsEmptyListAsync()
    {
        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver()
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [],
            cancellationToken: this.CancellationToken()
        );

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_CacheHit_DoesNotCallGoPlusAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", ADDRESS, isProxy: false));

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using HttpClient httpClient = new(handler);

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver()
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Equal(expected: ADDRESS, actual: result[0].Address);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_CacheMiss_FetchesFromGoPlusAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";
        const string JSON =
            """{"code":1,"result":{"0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48":{"is_open_source":"1","is_honeypot":"0","is_proxy":"0"}}}""";

        using FakeHttpHandler handler = new(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JSON, Encoding.UTF8, mediaType: "application/json"),
            }
        );
        using HttpClient httpClient = new(handler);

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver()
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Equal(expected: ADDRESS, actual: result[0].Address);
        Assert.True(result[0].IsOpenSource);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_CachedProxyContract_IncludesChildrenAsync()
    {
        const string PROXY_ADDRESS = "0xproxy00000000000000000000000000000000aa";
        const string IMPL_ADDRESS = "0ximpl000000000000000000000000000000000bb";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", PROXY_ADDRESS, isProxy: true));
        this._database.WithReturn<IReadOnlyList<GoPlusTokenSecurityRow>>([
            BuildRow("Ethereum", IMPL_ADDRESS, isProxy: false, parentAddress: PROXY_ADDRESS),
        ]);

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver()
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [PROXY_ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Equal(expected: 2, actual: result.Count);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_GoPlusAddressNotFound_SkipsItAsync()
    {
        const string ADDRESS = "0xdeadbeef0000000000000000000000000000dead";
        const string JSON = """{"code":1,"result":{}}""";

        using FakeHttpHandler handler = new(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JSON, Encoding.UTF8, mediaType: "application/json"),
            }
        );
        using HttpClient httpClient = new(handler);

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver()
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_ProxyContract_NoRpcConfigured_ImplNotResolvedAsync()
    {
        const string PROXY_ADDRESS = "0xc0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";
        string goPlusJson =
            "{\"code\":1,\"result\":{\""
            + PROXY_ADDRESS
            + "\":{\"is_open_source\":\"1\",\"is_honeypot\":\"0\",\"is_proxy\":\"1\"}}}";

        using FakeHttpHandler handler = new(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(goPlusJson, Encoding.UTF8, mediaType: "application/json"),
            }
        );
        using HttpClient httpClient = new(handler);

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver()
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [PROXY_ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Equal(expected: PROXY_ADDRESS, actual: result[0].Address);
        Assert.True(result[0].IsProxy);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_ProxyContract_GoPlusReturnsNoDataForImplAddress_OnlyProxyReturnedAsync()
    {
        const string PROXY_ADDRESS = "0xb0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";
        string goPlusJson1 = BuildProxyGoPlusJson(PROXY_ADDRESS);
        const string IMPL_SLOT = "0x0000000000000000000000009999567890abcdef9999567890abcdef99995678";

        GoPlusClient goPlusClient = CreateMultiResponseGoPlusClient([goPlusJson1, """{"code":1,"result":{}}"""]);
        ProxyResolverService proxyResolver = CreateProxyResolverWithRpc(
            rpcUrl: "https://rpc.example.com",
            rpcResponses: [BuildRpcSlotJson(IMPL_SLOT), BuildRpcSlotJson(IMPL_SLOT), BuildRpcSlotJson(IMPL_SLOT)]
        );

        ContractSecurityService service = this.CreateService(goPlusClient: goPlusClient, proxyResolver: proxyResolver);

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [PROXY_ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Equal(expected: PROXY_ADDRESS, actual: result[0].Address);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_ProxyContract_ResolvesImplementationAsync()
    {
        const string PROXY_ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";
        const string IMPL_ADDRESS = "0x1234567890abcdef1234567890abcdef12345678";
        const string IMPL_SLOT = "0x0000000000000000000000001234567890abcdef1234567890abcdef12345678";

        string goPlusJson2 =
            "{\"code\":1,\"result\":{\""
            + IMPL_ADDRESS
            + "\":{\"is_open_source\":\"1\",\"is_honeypot\":\"0\",\"is_proxy\":\"0\"}}}";

        GoPlusClient goPlusClient = CreateMultiResponseGoPlusClient([BuildProxyGoPlusJson(PROXY_ADDRESS), goPlusJson2]);
        ProxyResolverService proxyResolver = CreateProxyResolverWithRpc(
            rpcUrl: "https://rpc.example.com",
            rpcResponses: [BuildRpcSlotJson(IMPL_SLOT), BuildRpcSlotJson(IMPL_SLOT), BuildRpcSlotJson(IMPL_SLOT)]
        );

        ContractSecurityService service = this.CreateService(goPlusClient: goPlusClient, proxyResolver: proxyResolver);

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [PROXY_ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.NotEmpty(result);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_NonNumericBoolField_ParsedAsNullAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";
        // "is_honeypot" has a non-numeric string value; ParseBool returns null for unparseable input
        const string JSON =
            "{\"code\":1,\"result\":{\""
            + ADDRESS
            + "\":{\"is_open_source\":\"1\",\"is_honeypot\":\"maybe\",\"is_proxy\":\"0\"}}}";

        using FakeHttpHandler handler = new(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JSON, Encoding.UTF8, mediaType: "application/json"),
            }
        );
        using HttpClient httpClient = new(handler);

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver()
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Null(result[0].IsHoneypot);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_NumericTaxFields_ParsedCorrectlyAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";
        // Tax fields with numeric string values; ParseNum returns the parsed double
        // Also tests ParseNum when value is non-parseable ("n/a" → null)
        const string JSON =
            "{\"code\":1,\"result\":{\""
            + ADDRESS
            + "\":{\"is_open_source\":\"1\",\"is_honeypot\":\"0\",\"is_proxy\":\"0\","
            + "\"buy_tax\":\"0.05\",\"sell_tax\":\"n/a\",\"transfer_tax\":\"0\"}}}";

        using FakeHttpHandler handler = new(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JSON, Encoding.UTF8, mediaType: "application/json"),
            }
        );
        using HttpClient httpClient = new(handler);

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver()
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Equal(expected: 0.05, actual: result[0].BuyTax);
        Assert.Null(result[0].SellTax);
        Assert.Equal(expected: 0.0, actual: result[0].TransferTax);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_HoneypotIsCacheHit_DoesNotCallHoneypotIsClientAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", ADDRESS, isProxy: false));
        this._database.WithReturn<HoneypotIsTokenSecurityRow?>(BuildHoneypotIsRow(ADDRESS, isHoneypot: false));

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);
        IHoneypotIsClient honeypotIsClient = NoOpHoneypotIsClientFactory.Create();

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver(),
            honeypotIsClient: honeypotIsClient
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Equal(expected: 2, actual: result.Count);
        await honeypotIsClient
            .DidNotReceive()
            .FetchTokenSecurityAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true, 5.0, 99.0)]
    [InlineData(false, 0.0, 0.0)]
    public async Task GetContractSecurityForAddressesAsync_HoneypotIsCacheMiss_FetchesAndMergesBothSourcesAsync(
        bool honeypotVerdict,
        double buyTax,
        double sellTax
    )
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";
        const string JSON =
            """{"code":1,"result":{"0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48":{"is_open_source":"1","is_honeypot":"0","is_proxy":"0"}}}""";

        using FakeHttpHandler handler = new(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JSON, Encoding.UTF8, mediaType: "application/json"),
            }
        );
        using HttpClient httpClient = new(handler);

        IHoneypotIsClient honeypotIsClient = GetSubstitute<IHoneypotIsClient>();
        honeypotIsClient
            .FetchTokenSecurityAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(
                new Dictionary<string, HoneypotIsResult>(StringComparer.OrdinalIgnoreCase)
                {
                    [ADDRESS] = new()
                    {
                        IsHoneypot = honeypotVerdict,
                        BuyTax = buyTax,
                        SellTax = sellTax,
                        SimulationSuccess = true,
                    },
                }
            );

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver(),
            honeypotIsClient: honeypotIsClient
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Equal(expected: 2, actual: result.Count);

        ContractSecurityInfo goPlusInfo = Assert.Single(result, info =>
            string.Equals(info.Source, ContractSecuritySource.GoPlus, StringComparison.Ordinal)
        );
        Assert.False(goPlusInfo.IsHoneypot);

        ContractSecurityInfo honeypotIsInfo = Assert.Single(result, info =>
            string.Equals(info.Source, ContractSecuritySource.HoneypotIs, StringComparison.Ordinal)
        );
        Assert.Equal(expected: honeypotVerdict, actual: honeypotIsInfo.IsHoneypot);
        Assert.Equal(expected: buyTax / 100.0, actual: honeypotIsInfo.BuyTax);
        Assert.Equal(expected: sellTax / 100.0, actual: honeypotIsInfo.SellTax);
        Assert.True(honeypotIsInfo.SimulationSuccess);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_HoneypotIsReturnsNoData_OnlyGoPlusReturnedAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", ADDRESS, isProxy: false));

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver()
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Single(result);
        Assert.Equal(expected: ContractSecuritySource.GoPlus, actual: result[0].Source);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_WebacyCacheMiss_FetchesAndReturnsRiskFieldsAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", ADDRESS, isProxy: false));

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);

        IWebacyRiskClient webacyRiskClient = GetSubstitute<IWebacyRiskClient>();
        webacyRiskClient
            .FetchTokenRiskAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(
                new Dictionary<string, WebacyResult>(StringComparer.OrdinalIgnoreCase)
                {
                    [ADDRESS] = new()
                    {
                        RiskScore = 42.5,
                        RiskLevel = "medium",
                        IssueCount = 3,
                        HighRiskIssueCount = 1,
                        MediumRiskIssueCount = 2,
                    },
                }
            );

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver(),
            webacyRiskClient: webacyRiskClient
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Equal(expected: 2, actual: result.Count);

        ContractSecurityInfo webacyInfo = Assert.Single(result, info =>
            string.Equals(info.Source, ContractSecuritySource.Webacy, StringComparison.Ordinal)
        );
        Assert.Equal(expected: ADDRESS, actual: webacyInfo.Address);
        Assert.Equal(expected: 42.5, actual: webacyInfo.RiskScore);
        Assert.Equal(expected: "medium", actual: webacyInfo.RiskLevel);
        Assert.Equal(expected: 3, actual: webacyInfo.IssueCount);
        Assert.Equal(expected: 1, actual: webacyInfo.HighRiskIssueCount);
        Assert.Equal(expected: 2, actual: webacyInfo.MediumRiskIssueCount);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_WebacyCacheHit_DoesNotCallWebacyClientAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", ADDRESS, isProxy: false));
        this._database.WithReturn<WebacyTokenRiskRow?>(BuildWebacyRow(ADDRESS, riskScore: 10.0));

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);
        IWebacyRiskClient webacyRiskClient = NoOpWebacyRiskClientFactory.Create();

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver(),
            webacyRiskClient: webacyRiskClient
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        ContractSecurityInfo webacyInfo = Assert.Single(result, info =>
            string.Equals(info.Source, ContractSecuritySource.Webacy, StringComparison.Ordinal)
        );
        Assert.Equal(expected: 10.0, actual: webacyInfo.RiskScore);
        await webacyRiskClient
            .DidNotReceive()
            .FetchTokenRiskAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_WebacyReturnsNoData_NoWebacyRowReturnedAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", ADDRESS, isProxy: false));

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);
        IWebacyRiskClient webacyRiskClient = NoOpWebacyRiskClientFactory.Create();

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver(),
            webacyRiskClient: webacyRiskClient
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.DoesNotContain(result, info =>
            string.Equals(info.Source, ContractSecuritySource.Webacy, StringComparison.Ordinal)
        );
        await webacyRiskClient
            .Received(1)
            .FetchTokenRiskAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_DeFiShieldCacheMiss_FetchesAndReturnsRiskFieldsAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", ADDRESS, isProxy: false));

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);

        IDeFiShieldClient deFiShieldClient = GetSubstitute<IDeFiShieldClient>();
        deFiShieldClient
            .FetchContractSecurityAsync(
                Arg.Any<string>(),
                Arg.Any<IReadOnlyList<string>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(
                new Dictionary<string, DeFiShieldResult>(StringComparer.OrdinalIgnoreCase)
                {
                    [ADDRESS] = new()
                    {
                        RiskLevel = "High",
                        IssueCount = 5,
                        HighRiskIssueCount = 2,
                        MediumRiskIssueCount = 1,
                    },
                }
            );

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver(),
            deFiShieldClient: deFiShieldClient
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.Equal(expected: 2, actual: result.Count);

        ContractSecurityInfo deFiShieldInfo = Assert.Single(result, info =>
            string.Equals(info.Source, ContractSecuritySource.DeFiShield, StringComparison.Ordinal)
        );
        Assert.Equal(expected: "Ethereum", actual: deFiShieldInfo.Chain);
        Assert.Equal(expected: ADDRESS, actual: deFiShieldInfo.Address);
        Assert.Equal(expected: "High", actual: deFiShieldInfo.RiskLevel);
        Assert.Equal(expected: 5, actual: deFiShieldInfo.IssueCount);
        Assert.Equal(expected: 2, actual: deFiShieldInfo.HighRiskIssueCount);
        Assert.Equal(expected: 1, actual: deFiShieldInfo.MediumRiskIssueCount);
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_DeFiShieldCacheHit_DoesNotCallDeFiShieldClientAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", ADDRESS, isProxy: false));
        this._database.WithReturn<DeFiShieldContractSecurityRow?>(BuildDeFiShieldRow(ADDRESS, riskLevel: "Medium"));

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);
        IDeFiShieldClient deFiShieldClient = NoOpDeFiShieldClientFactory.Create();

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver(),
            deFiShieldClient: deFiShieldClient
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        ContractSecurityInfo deFiShieldInfo = Assert.Single(result, info =>
            string.Equals(info.Source, ContractSecuritySource.DeFiShield, StringComparison.Ordinal)
        );
        Assert.Equal(expected: "Medium", actual: deFiShieldInfo.RiskLevel);
        await deFiShieldClient
            .DidNotReceive()
            .FetchContractSecurityAsync(
                Arg.Any<string>(),
                Arg.Any<IReadOnlyList<string>>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task GetContractSecurityForAddressesAsync_DeFiShieldReturnsNoData_NoDeFiShieldRowReturnedAsync()
    {
        const string ADDRESS = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

        this._database.WithReturn<GoPlusTokenSecurityRow?>(BuildRow("Ethereum", ADDRESS, isProxy: false));

        using FakeHttpHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK));
        using HttpClient httpClient = new(handler);
        IDeFiShieldClient deFiShieldClient = NoOpDeFiShieldClientFactory.Create();

        ContractSecurityService service = this.CreateService(
            goPlusClient: CreateGoPlusClient(httpClient),
            proxyResolver: CreateNoOpProxyResolver(),
            deFiShieldClient: deFiShieldClient
        );

        IReadOnlyList<ContractSecurityInfo> result = await service.GetContractSecurityForAddressesAsync(
            chain: "Ethereum",
            addresses: [ADDRESS],
            cancellationToken: this.CancellationToken()
        );

        Assert.DoesNotContain(result, info =>
            string.Equals(info.Source, ContractSecuritySource.DeFiShield, StringComparison.Ordinal)
        );
        await deFiShieldClient
            .Received(1)
            .FetchContractSecurityAsync(
                Arg.Any<string>(),
                Arg.Any<IReadOnlyList<string>>(),
                Arg.Any<CancellationToken>()
            );
    }

    private static DeFiShieldContractSecurityRow BuildDeFiShieldRow(string address, string? riskLevel)
    {
        return new DeFiShieldContractSecurityRow(
            Chain: "Ethereum",
            Address: address,
            RiskLevel: riskLevel,
            IssueCount: 0,
            HighRiskIssueCount: 0,
            MediumRiskIssueCount: 0,
            DateCreated: FixedNow - TimeSpan.FromHours(1),
            DateUpdated: FixedNow - TimeSpan.FromHours(1),
            DataDate: null
        );
    }

    private static WebacyTokenRiskRow BuildWebacyRow(string address, double? riskScore)
    {
        return new WebacyTokenRiskRow(
            Chain: "Ethereum",
            Address: address,
            RiskScore: riskScore,
            RiskLevel: "low",
            IssueCount: 0,
            HighRiskIssueCount: 0,
            MediumRiskIssueCount: 0,
            DateCreated: FixedNow - TimeSpan.FromHours(1),
            DateUpdated: FixedNow - TimeSpan.FromHours(1),
            DataDate: null
        );
    }

    private static HoneypotIsTokenSecurityRow BuildHoneypotIsRow(string address, bool? isHoneypot)
    {
        return new HoneypotIsTokenSecurityRow(
            Chain: "Ethereum",
            Address: address,
            IsHoneypot: isHoneypot,
            BuyTax: null,
            SellTax: null,
            SimulationSuccess: true,
            DateCreated: FixedNow - TimeSpan.FromHours(1),
            DateUpdated: FixedNow - TimeSpan.FromHours(1),
            DataDate: null
        );
    }

    private static string BuildProxyGoPlusJson(string address)
    {
        return "{\"code\":1,\"result\":{\""
            + address
            + "\":{\"is_open_source\":\"1\",\"is_honeypot\":\"0\",\"is_proxy\":\"1\"}}}";
    }

    private static string BuildRpcSlotJson(string slot)
    {
        return "{\"jsonrpc\":\"2.0\",\"result\":\"" + slot + "\",\"id\":1}";
    }

    private sealed class MultiResponseHttpHandler : HttpMessageHandler
    {
        private readonly string[] _responses;
        private int _index;

        public MultiResponseHttpHandler(string[] responses)
        {
            this._responses = responses;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            string json =
                this._index < this._responses.Length ? this._responses[this._index++] : """{"code":1,"result":{}}""";

            HttpResponseMessage response = new(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, mediaType: "application/json"),
            };

            return Task.FromResult(response);
        }
    }

    private sealed class FakeHttpHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage _response;

        public FakeHttpHandler(HttpResponseMessage response) => this._response = response;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            return Task.FromResult(this._response);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                this._response.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
