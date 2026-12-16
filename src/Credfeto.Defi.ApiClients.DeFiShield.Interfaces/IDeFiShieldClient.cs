using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Credfeto.Defi.Data.Models.Models;

namespace Credfeto.Defi.ApiClients.DeFiShield.Interfaces;

public interface IDeFiShieldClient
{
    ValueTask<IReadOnlyDictionary<string, DeFiShieldResult>> FetchContractSecurityAsync(
        string chain,
        IReadOnlyList<string> addresses,
        CancellationToken cancellationToken
    );
}
