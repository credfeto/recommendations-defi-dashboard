using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Credfeto.Database.Interfaces;
using Credfeto.Defi.Storage.Database.Mappers;
using Credfeto.Defi.Storage.Database.Rows;

namespace Credfeto.Defi.Storage.Database;

internal static partial class DeFiShieldDatabase
{
    [SqlObjectMap("DeFiShield.ContractSecurity_Sync", SqlObjectType.STORED_PROCEDURE, SqlDialect.MICROSOFT_SQL_SERVER)]
    public static partial ValueTask ContractSecurity_SyncAsync(
        DbConnection connection,
        [SqlFieldMap<DeFiShieldContractSecuritySyncRowMapper, IReadOnlyList<DeFiShieldContractSecuritySyncRow>>]
            IReadOnlyList<DeFiShieldContractSecuritySyncRow> rows,
        CancellationToken cancellationToken
    );

    [SqlObjectMap(
        "DeFiShield.ContractSecurity_GetByChainAndAddress",
        SqlObjectType.STORED_PROCEDURE,
        SqlDialect.MICROSOFT_SQL_SERVER
    )]
    public static partial ValueTask<DeFiShieldContractSecurityRow?> ContractSecurity_GetByChainAndAddressAsync(
        DbConnection connection,
        string chain,
        string address,
        CancellationToken cancellationToken
    );
}
