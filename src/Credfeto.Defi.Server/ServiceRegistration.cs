using Credfeto.Defi.ApiClients.CoinGecko;
using Credfeto.Defi.ApiClients.DeFiShield;
using Credfeto.Defi.ApiClients.Webacy;
using Credfeto.Defi.Data.Models.Config;
using Credfeto.Defi.Data.Models.Json;
using Credfeto.Defi.Mcp;
using Credfeto.Defi.Server.Composition;
using Credfeto.Defi.Storage;
using Credfeto.Defi.Storage.Configuration;
using Credfeto.Services.Startup;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Credfeto.Defi.Server;

internal static class ServiceRegistration
{
    public static WebApplicationBuilder AddDefiServices(this WebApplicationBuilder builder)
    {
        _ = builder
            .Services.AddOptions<DatabaseConfiguration>()
            .Bind(builder.Configuration.GetSection("DatabaseConfiguration"))
            .ValidateOnStart();

        _ = builder.Services.AddOptions<RpcConfig>().BindConfiguration("Rpc");

        _ = builder.Services.AddOptions<CoinGeckoOptions>().BindConfiguration("CoinGecko");

        _ = builder.Services.AddOptions<WebacyOptions>().BindConfiguration("Webacy");

        _ = builder.Services.AddOptions<DeFiShieldOptions>().BindConfiguration("DeFiShield");

        _ = builder
            .Services.AddStorage()
            .AddRunOnStartupServices()
            .AddDefiBusinessServices()
            .AddMcpTools()
            .ConfigureHttpJsonOptions(options =>
                options.SerializerOptions.TypeInfoResolverChain.Insert(index: 0, item: AppJsonContext.Default)
            );

        return builder;
    }
}
