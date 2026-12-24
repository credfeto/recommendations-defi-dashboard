using System;
using System.Collections.Generic;
using System.Threading;
using Credfeto.Defi.ApiClients.DeFiShield.Interfaces;
using Credfeto.Defi.Data.Models.Models;
using FunFair.Test.Common;
using NSubstitute;

namespace Credfeto.Defi.Server.Tests.Common;

public sealed class NoOpDeFiShieldClientFactory : TestBase
{
    public static IDeFiShieldClient Create()
    {
        IDeFiShieldClient client = GetSubstitute<IDeFiShieldClient>();
        client
            .FetchContractSecurityAsync(
                Arg.Any<string>(),
                Arg.Any<IReadOnlyList<string>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(new Dictionary<string, DeFiShieldResult>(StringComparer.OrdinalIgnoreCase));

        return client;
    }
}
