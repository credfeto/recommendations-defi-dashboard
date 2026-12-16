using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Credfeto.Database;
using Credfeto.Defi.Data.Models.Models;
using Credfeto.Defi.Storage.Database;
using Credfeto.Defi.Storage.Database.Mappers;
using Credfeto.Defi.Storage.Database.Rows;

namespace Credfeto.Defi.Storage;

public sealed class ContractSecurityCacheService
{
    private static readonly TimeSpan SecurityTtl = TimeSpan.FromHours(24);

    private readonly IDatabase _database;
    private readonly TimeProvider _timeProvider;

    public ContractSecurityCacheService(IDatabase database, TimeProvider timeProvider)
    {
        this._database = database;
        this._timeProvider = timeProvider;
    }

    public async ValueTask<ContractSecurityInfo?> GetAsync(
        string chain,
        string address,
        CancellationToken cancellationToken
    )
    {
        DateTimeOffset now = this._timeProvider.GetUtcNow();

        GoPlusTokenSecurityRow? row = await this._database.ExecuteAsync(
            action: (c, ct) =>
                GoPlusDatabase.TokenSecurity_GetByChainAndAddressAsync(
                    connection: c,
                    chain: chain,
                    address: address.ToLowerInvariant(),
                    cancellationToken: ct
                ),
            cancellationToken: cancellationToken
        );

        if (row is null || now - row.DateUpdated >= SecurityTtl)
        {
            return null;
        }

        return MapToModel(row);
    }

    public async ValueTask<IReadOnlyList<ContractSecurityInfo>> GetChildrenAsync(
        string chain,
        string parentAddress,
        CancellationToken cancellationToken
    )
    {
        IReadOnlyList<GoPlusTokenSecurityRow> rows = await this._database.ExecuteAsync(
            action: (c, ct) =>
                GoPlusDatabase.TokenSecurity_GetChildrenByParentAddressAsync(
                    connection: c,
                    chain: chain,
                    parentAddress: parentAddress,
                    cancellationToken: ct
                ),
            cancellationToken: cancellationToken
        );

        ContractSecurityInfo[] result = new ContractSecurityInfo[rows.Count];

        for (int i = 0; i < rows.Count; i++)
        {
            result[i] = MapToModel(rows[i]);
        }

        return result;
    }

    public ValueTask SetAsync(ContractSecurityInfo info, CancellationToken cancellationToken)
    {
        GoPlusTokenSecuritySyncRow row = new(
            Chain: info.Chain,
            Address: info.Address,
            ParentAddress: info.ParentAddress,
            IsOpenSource: info.IsOpenSource,
            IsHoneypot: info.IsHoneypot,
            IsProxy: info.IsProxy,
            BuyTax: info.BuyTax,
            SellTax: info.SellTax,
            TransferTax: info.TransferTax,
            CannotBuy: info.CannotBuy,
            HoneypotWithSameCreator: info.HoneypotWithSameCreator,
            TokenName: info.TokenName,
            TokenSymbol: info.TokenSymbol
        );

        return this._database.ExecuteAsync(
            action: (c, ct) =>
                GoPlusDatabase.TokenSecurity_SyncAsync(connection: c, rows: [row], cancellationToken: ct),
            cancellationToken: cancellationToken
        );
    }

    public async ValueTask<ContractSecurityInfo?> GetHoneypotIsAsync(
        string chain,
        string address,
        CancellationToken cancellationToken
    )
    {
        DateTimeOffset now = this._timeProvider.GetUtcNow();

        HoneypotIsTokenSecurityRow? row = await this._database.ExecuteAsync(
            action: (c, ct) =>
                HoneypotIsDatabase.TokenSecurity_GetByChainAndAddressAsync(
                    connection: c,
                    chain: chain,
                    address: address.ToLowerInvariant(),
                    cancellationToken: ct
                ),
            cancellationToken: cancellationToken
        );

        if (row is null || now - row.DateUpdated >= SecurityTtl)
        {
            return null;
        }

        return MapToModel(row);
    }

    public ValueTask SetHoneypotIsAsync(ContractSecurityInfo info, CancellationToken cancellationToken)
    {
        HoneypotIsTokenSecuritySyncRow row = new(
            Chain: info.Chain,
            Address: info.Address,
            IsHoneypot: info.IsHoneypot,
            BuyTax: info.BuyTax,
            SellTax: info.SellTax,
            SimulationSuccess: info.SimulationSuccess
        );

        return this._database.ExecuteAsync(
            action: (c, ct) =>
                HoneypotIsDatabase.TokenSecurity_SyncAsync(connection: c, rows: [row], cancellationToken: ct),
            cancellationToken: cancellationToken
        );
    }

    public async ValueTask<ContractSecurityInfo?> GetWebacyAsync(
        string chain,
        string address,
        CancellationToken cancellationToken
    )
    {
        DateTimeOffset now = this._timeProvider.GetUtcNow();

        WebacyTokenRiskRow? row = await this._database.ExecuteAsync(
            action: (c, ct) =>
                WebacyDatabase.TokenRisk_GetByChainAndAddressAsync(
                    connection: c,
                    chain: chain,
                    address: address.ToLowerInvariant(),
                    cancellationToken: ct
                ),
            cancellationToken: cancellationToken
        );

        if (row is null || now - row.DateUpdated >= SecurityTtl)
        {
            return null;
        }

        return MapToModel(row);
    }

    public ValueTask SetWebacyAsync(ContractSecurityInfo info, CancellationToken cancellationToken)
    {
        WebacyTokenRiskSyncRow row = new(
            Chain: info.Chain,
            Address: info.Address,
            RiskScore: info.RiskScore,
            RiskLevel: info.RiskLevel,
            IssueCount: info.IssueCount,
            HighRiskIssueCount: info.HighRiskIssueCount,
            MediumRiskIssueCount: info.MediumRiskIssueCount
        );

        return this._database.ExecuteAsync(
            action: (c, ct) => WebacyDatabase.TokenRisk_SyncAsync(connection: c, rows: [row], cancellationToken: ct),
            cancellationToken: cancellationToken
        );
    }

    public async ValueTask<ContractSecurityInfo?> GetDeFiShieldAsync(
        string chain,
        string address,
        CancellationToken cancellationToken
    )
    {
        DateTimeOffset now = this._timeProvider.GetUtcNow();

        DeFiShieldContractSecurityRow? row = await this._database.ExecuteAsync(
            action: (c, ct) =>
                DeFiShieldDatabase.ContractSecurity_GetByChainAndAddressAsync(
                    connection: c,
                    chain: chain,
                    address: address.ToLowerInvariant(),
                    cancellationToken: ct
                ),
            cancellationToken: cancellationToken
        );

        if (row is null || now - row.DateUpdated >= SecurityTtl)
        {
            return null;
        }

        return MapToModel(row);
    }

    public ValueTask SetDeFiShieldAsync(ContractSecurityInfo info, CancellationToken cancellationToken)
    {
        DeFiShieldContractSecuritySyncRow row = new(
            Chain: info.Chain,
            Address: info.Address,
            RiskLevel: info.RiskLevel,
            IssueCount: info.IssueCount,
            HighRiskIssueCount: info.HighRiskIssueCount,
            MediumRiskIssueCount: info.MediumRiskIssueCount
        );

        return this._database.ExecuteAsync(
            action: (c, ct) =>
                DeFiShieldDatabase.ContractSecurity_SyncAsync(connection: c, rows: [row], cancellationToken: ct),
            cancellationToken: cancellationToken
        );
    }

    private static ContractSecurityInfo MapToModel(GoPlusTokenSecurityRow row)
    {
        return new ContractSecurityInfo
        {
            Chain = row.Chain,
            Address = row.Address,
            Source = ContractSecuritySource.GoPlus,
            ParentAddress = row.ParentAddress,
            IsOpenSource = row.IsOpenSource,
            IsHoneypot = row.IsHoneypot,
            IsProxy = row.IsProxy,
            BuyTax = row.BuyTax,
            SellTax = row.SellTax,
            TransferTax = row.TransferTax,
            CannotBuy = row.CannotBuy,
            HoneypotWithSameCreator = row.HoneypotWithSameCreator,
            TokenName = row.TokenName,
            TokenSymbol = row.TokenSymbol,
        };
    }

    private static ContractSecurityInfo MapToModel(HoneypotIsTokenSecurityRow row)
    {
        return new ContractSecurityInfo
        {
            Chain = row.Chain,
            Address = row.Address,
            Source = ContractSecuritySource.HoneypotIs,
            IsHoneypot = row.IsHoneypot,
            BuyTax = row.BuyTax,
            SellTax = row.SellTax,
            SimulationSuccess = row.SimulationSuccess,
        };
    }

    private static ContractSecurityInfo MapToModel(WebacyTokenRiskRow row)
    {
        return new ContractSecurityInfo
        {
            Chain = row.Chain,
            Address = row.Address,
            Source = ContractSecuritySource.Webacy,
            RiskScore = row.RiskScore,
            RiskLevel = row.RiskLevel,
            IssueCount = row.IssueCount,
            HighRiskIssueCount = row.HighRiskIssueCount,
            MediumRiskIssueCount = row.MediumRiskIssueCount,
        };
    }

    private static ContractSecurityInfo MapToModel(DeFiShieldContractSecurityRow row)
    {
        return new ContractSecurityInfo
        {
            Chain = row.Chain,
            Address = row.Address,
            Source = ContractSecuritySource.DeFiShield,
            RiskLevel = row.RiskLevel,
            IssueCount = row.IssueCount,
            HighRiskIssueCount = row.HighRiskIssueCount,
            MediumRiskIssueCount = row.MediumRiskIssueCount,
        };
    }
}
