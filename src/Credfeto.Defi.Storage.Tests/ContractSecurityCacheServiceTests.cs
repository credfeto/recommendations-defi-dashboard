using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Credfeto.Defi.Data.Models.Models;
using Credfeto.Defi.Storage;
using Credfeto.Defi.Storage.Database.Rows;
using FunFair.Test.Common;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Credfeto.Defi.Storage.Tests;

public sealed class ContractSecurityCacheServiceTests : TestBase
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

    private static readonly GoPlusTokenSecurityRow SampleRow = new(
        Chain: "Ethereum",
        Address: "0xabc123def456abc123def456abc123def456abc1",
        ParentAddress: null,
        IsOpenSource: true,
        IsHoneypot: false,
        IsProxy: false,
        BuyTax: 0.0,
        SellTax: 0.0,
        TransferTax: 0.0,
        CannotBuy: false,
        HoneypotWithSameCreator: false,
        TokenName: "TestToken",
        TokenSymbol: "TEST",
        DateCreated: FixedNow - TimeSpan.FromHours(1),
        DateUpdated: FixedNow - TimeSpan.FromHours(1),
        DataDate: null
    );

    private readonly FakeDatabase _database;
    private readonly FakeTimeProvider _timeProvider;
    private readonly ContractSecurityCacheService _cache;

    public ContractSecurityCacheServiceTests()
    {
        this._timeProvider = new FakeTimeProvider(startDateTime: FixedNow);
        this._database = new FakeDatabase();
        this._cache = new ContractSecurityCacheService(database: this._database, timeProvider: this._timeProvider);
    }

    [Fact]
    public async Task GetAsync_CacheMiss_ReturnsNullAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        ContractSecurityInfo? result = await this._cache.GetAsync(
            chain: "Ethereum",
            address: "0xdeadbeef0000000000000000000000000000dead",
            cancellationToken: cancellationToken
        );

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_FreshEntry_ReturnsMappedInfoAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();
        this._database.WithReturn<GoPlusTokenSecurityRow?>(SampleRow);

        ContractSecurityInfo? result = await this._cache.GetAsync(
            chain: SampleRow.Chain,
            address: SampleRow.Address,
            cancellationToken: cancellationToken
        );

        Assert.NotNull(result);
        Assert.Equal(expected: SampleRow.Chain, actual: result.Chain);
        Assert.Equal(expected: SampleRow.Address, actual: result.Address);
        Assert.Equal(expected: SampleRow.TokenName, actual: result.TokenName);
        Assert.True(result.IsOpenSource);
        Assert.False(result.IsHoneypot);
    }

    [Fact]
    public async Task GetAsync_ExpiredEntry_ReturnsNullAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        GoPlusTokenSecurityRow expiredRow = SampleRow with { DateUpdated = FixedNow - TimeSpan.FromHours(25) };
        this._database.WithReturn<GoPlusTokenSecurityRow?>(expiredRow);

        ContractSecurityInfo? result = await this._cache.GetAsync(
            chain: SampleRow.Chain,
            address: SampleRow.Address,
            cancellationToken: cancellationToken
        );

        Assert.Null(result);
    }

    [Fact]
    public async Task GetChildrenAsync_NoChildren_ReturnsEmptyListAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();
        this._database.WithReturn<IReadOnlyList<GoPlusTokenSecurityRow>>([]);

        IReadOnlyList<ContractSecurityInfo> children = await this._cache.GetChildrenAsync(
            chain: "Ethereum",
            parentAddress: "0xdeadbeef0000000000000000000000000000dead",
            cancellationToken: cancellationToken
        );

        Assert.Empty(children);
    }

    [Fact]
    public async Task GetChildrenAsync_WithChildren_ReturnsChildrenAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        const string PARENT_ADDRESS = "0xparent00000000000000000000000000000000ab";

        GoPlusTokenSecurityRow childRow = new(
            Chain: "Ethereum",
            Address: "0xchild000000000000000000000000000000000ab",
            ParentAddress: PARENT_ADDRESS,
            IsOpenSource: null,
            IsHoneypot: null,
            IsProxy: false,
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

        this._database.WithReturn<IReadOnlyList<GoPlusTokenSecurityRow>>([childRow]);

        IReadOnlyList<ContractSecurityInfo> children = await this._cache.GetChildrenAsync(
            chain: "Ethereum",
            parentAddress: PARENT_ADDRESS,
            cancellationToken: cancellationToken
        );

        Assert.Single(children);
    }

    [Fact]
    public async Task SetAsync_CallsSyncAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        ContractSecurityInfo info = new()
        {
            Chain = "Arbitrum",
            Address = "0xnullable0000000000000000000000000000001a",
            Source = ContractSecuritySource.GoPlus,
        };

        await this._cache.SetAsync(info: info, cancellationToken: cancellationToken);
    }

    [Fact]
    public async Task GetHoneypotIsAsync_CacheMiss_ReturnsNullAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        ContractSecurityInfo? result = await this._cache.GetHoneypotIsAsync(
            chain: "Ethereum",
            address: "0xdeadbeef0000000000000000000000000000dead",
            cancellationToken: cancellationToken
        );

        Assert.Null(result);
    }

    [Fact]
    public async Task GetHoneypotIsAsync_FreshEntry_ReturnsMappedInfoAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        HoneypotIsTokenSecurityRow row = new(
            Chain: "Ethereum",
            Address: "0xabc123def456abc123def456abc123def456abc1",
            IsHoneypot: true,
            BuyTax: 5.0,
            SellTax: 99.0,
            SimulationSuccess: true,
            DateCreated: FixedNow - TimeSpan.FromHours(1),
            DateUpdated: FixedNow - TimeSpan.FromHours(1),
            DataDate: null
        );
        this._database.WithReturn<HoneypotIsTokenSecurityRow?>(row);

        ContractSecurityInfo? result = await this._cache.GetHoneypotIsAsync(
            chain: row.Chain,
            address: row.Address,
            cancellationToken: cancellationToken
        );

        Assert.NotNull(result);
        Assert.Equal(expected: ContractSecuritySource.HoneypotIs, actual: result.Source);
        Assert.True(result.IsHoneypot);
        Assert.Equal(expected: 5.0, actual: result.BuyTax);
        Assert.Equal(expected: 99.0, actual: result.SellTax);
        Assert.True(result.SimulationSuccess);
    }

    [Fact]
    public async Task GetHoneypotIsAsync_ExpiredEntry_ReturnsNullAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        HoneypotIsTokenSecurityRow row = new(
            Chain: "Ethereum",
            Address: "0xabc123def456abc123def456abc123def456abc1",
            IsHoneypot: true,
            BuyTax: null,
            SellTax: null,
            SimulationSuccess: true,
            DateCreated: FixedNow - TimeSpan.FromHours(25),
            DateUpdated: FixedNow - TimeSpan.FromHours(25),
            DataDate: null
        );
        this._database.WithReturn<HoneypotIsTokenSecurityRow?>(row);

        ContractSecurityInfo? result = await this._cache.GetHoneypotIsAsync(
            chain: row.Chain,
            address: row.Address,
            cancellationToken: cancellationToken
        );

        Assert.Null(result);
    }

    [Fact]
    public async Task SetHoneypotIsAsync_CallsSyncAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        ContractSecurityInfo info = new()
        {
            Chain = "Ethereum",
            Address = "0xnullable0000000000000000000000000000001a",
            Source = ContractSecuritySource.HoneypotIs,
            IsHoneypot = false,
        };

        await this._cache.SetHoneypotIsAsync(info: info, cancellationToken: cancellationToken);
    }

    [Fact]
    public async Task GetWebacyAsync_CacheMiss_ReturnsNullAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        ContractSecurityInfo? result = await this._cache.GetWebacyAsync(
            chain: "Ethereum",
            address: "0xdeadbeef0000000000000000000000000000dead",
            cancellationToken: cancellationToken
        );

        Assert.Null(result);
    }

    [Fact]
    public async Task GetWebacyAsync_FreshEntry_ReturnsMappedInfoAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        WebacyTokenRiskRow row = new(
            Chain: "Ethereum",
            Address: "0xabc123def456abc123def456abc123def456abc1",
            RiskScore: 42.5,
            RiskLevel: "Medium",
            IssueCount: 3,
            HighRiskIssueCount: 1,
            MediumRiskIssueCount: 2,
            DateCreated: FixedNow - TimeSpan.FromHours(1),
            DateUpdated: FixedNow - TimeSpan.FromHours(1),
            DataDate: null
        );
        this._database.WithReturn<WebacyTokenRiskRow?>(row);

        ContractSecurityInfo? result = await this._cache.GetWebacyAsync(
            chain: row.Chain,
            address: row.Address,
            cancellationToken: cancellationToken
        );

        Assert.NotNull(result);
        Assert.Equal(expected: ContractSecuritySource.Webacy, actual: result.Source);
        Assert.Equal(expected: 42.5, actual: result.RiskScore);
        Assert.Equal(expected: "Medium", actual: result.RiskLevel);
        Assert.Equal(expected: 3, actual: result.IssueCount);
        Assert.Equal(expected: 1, actual: result.HighRiskIssueCount);
        Assert.Equal(expected: 2, actual: result.MediumRiskIssueCount);
    }

    [Fact]
    public async Task GetWebacyAsync_ExpiredEntry_ReturnsNullAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        WebacyTokenRiskRow row = new(
            Chain: "Ethereum",
            Address: "0xabc123def456abc123def456abc123def456abc1",
            RiskScore: 10.0,
            RiskLevel: "Low",
            IssueCount: 0,
            HighRiskIssueCount: 0,
            MediumRiskIssueCount: 0,
            DateCreated: FixedNow - TimeSpan.FromHours(25),
            DateUpdated: FixedNow - TimeSpan.FromHours(25),
            DataDate: null
        );
        this._database.WithReturn<WebacyTokenRiskRow?>(row);

        ContractSecurityInfo? result = await this._cache.GetWebacyAsync(
            chain: row.Chain,
            address: row.Address,
            cancellationToken: cancellationToken
        );

        Assert.Null(result);
    }

    [Fact]
    public async Task SetWebacyAsync_CallsSyncAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        ContractSecurityInfo info = new()
        {
            Chain = "Ethereum",
            Address = "0xnullable0000000000000000000000000000001a",
            Source = ContractSecuritySource.Webacy,
            RiskScore = 75.0,
            RiskLevel = "High",
        };

        await this._cache.SetWebacyAsync(info: info, cancellationToken: cancellationToken);
    }

    [Fact]
    public async Task GetDeFiShieldAsync_CacheMiss_ReturnsNullAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        ContractSecurityInfo? result = await this._cache.GetDeFiShieldAsync(
            chain: "Ethereum",
            address: "0xdeadbeef0000000000000000000000000000dead",
            cancellationToken: cancellationToken
        );

        Assert.Null(result);
    }

    [Fact]
    public async Task GetDeFiShieldAsync_FreshEntry_ReturnsMappedInfoAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        DeFiShieldContractSecurityRow row = new(
            Chain: "Ethereum",
            Address: "0xabc123def456abc123def456abc123def456abc1",
            RiskLevel: "Medium",
            IssueCount: 3,
            HighRiskIssueCount: 1,
            MediumRiskIssueCount: 2,
            DateCreated: FixedNow - TimeSpan.FromHours(1),
            DateUpdated: FixedNow - TimeSpan.FromHours(1),
            DataDate: null
        );
        this._database.WithReturn<DeFiShieldContractSecurityRow?>(row);

        ContractSecurityInfo? result = await this._cache.GetDeFiShieldAsync(
            chain: row.Chain,
            address: row.Address,
            cancellationToken: cancellationToken
        );

        Assert.NotNull(result);
        Assert.Equal(expected: ContractSecuritySource.DeFiShield, actual: result.Source);
        Assert.Equal(expected: "Ethereum", actual: result.Chain);
        Assert.Equal(expected: "0xabc123def456abc123def456abc123def456abc1", actual: result.Address);
        Assert.Null(result.RiskScore);
        Assert.Equal(expected: "Medium", actual: result.RiskLevel);
        Assert.Equal(expected: 3, actual: result.IssueCount);
        Assert.Equal(expected: 1, actual: result.HighRiskIssueCount);
        Assert.Equal(expected: 2, actual: result.MediumRiskIssueCount);
    }

    [Fact]
    public async Task GetDeFiShieldAsync_ExpiredEntry_ReturnsNullAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        DeFiShieldContractSecurityRow row = new(
            Chain: "Ethereum",
            Address: "0xabc123def456abc123def456abc123def456abc1",
            RiskLevel: "Low",
            IssueCount: 0,
            HighRiskIssueCount: 0,
            MediumRiskIssueCount: 0,
            DateCreated: FixedNow - TimeSpan.FromHours(25),
            DateUpdated: FixedNow - TimeSpan.FromHours(25),
            DataDate: null
        );
        this._database.WithReturn<DeFiShieldContractSecurityRow?>(row);

        ContractSecurityInfo? result = await this._cache.GetDeFiShieldAsync(
            chain: row.Chain,
            address: row.Address,
            cancellationToken: cancellationToken
        );

        Assert.Null(result);
    }

    [Fact]
    public async Task SetDeFiShieldAsync_CallsSyncAsync()
    {
        CancellationToken cancellationToken = this.CancellationToken();

        ContractSecurityInfo info = new()
        {
            Chain = "Ethereum",
            Address = "0xnullable0000000000000000000000000000001a",
            Source = ContractSecuritySource.DeFiShield,
            RiskLevel = "High",
        };

        await this._cache.SetDeFiShieldAsync(info: info, cancellationToken: cancellationToken);
    }
}
