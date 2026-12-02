using System;
using System.Net;
using Microsoft.Extensions.Logging;

namespace Credfeto.Defi.ApiClients.DeFiShield.LoggingExtensions;

internal static partial class DeFiShieldClientLoggingExtensions
{
    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Warning,
        Message = "Failed to fetch contract security from De.Fi Shield for chain {Chain} address {Address}"
    )]
    public static partial void FetchContractSecurityFailed(
        this ILogger logger,
        string chain,
        string address,
        Exception exception
    );

    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Information,
        Message = "De.Fi Shield returned {StatusCode} for chain {Chain} address {Address}; no security data recorded"
    )]
    public static partial void FetchContractSecurityUnavailable(
        this ILogger logger,
        string chain,
        string address,
        HttpStatusCode statusCode
    );

    [LoggerMessage(
        EventId = 3,
        Level = LogLevel.Warning,
        Message = "De.Fi Shield returned errors for chain {Chain} address {Address}: {Errors}"
    )]
    public static partial void FetchContractSecurityErrors(
        this ILogger logger,
        string chain,
        string address,
        string errors
    );
}
