# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

<!--
Please ADD ALL Changes to the UNRELEASED SECTION and not a specific release
-->

## [Unreleased]
### Security
### Added
- **Data source column** — each pool row now shows whether data originates from DefiLlama or Pendle
- **`HackInfo` shared type** — new interface in `@shared` for exploit incident data
- JSON Schema validation and response serialization for all Fastify API routes via schemas.ts
- GitHub Actions CI workflows for tests, build, and code quality checks
- Add MCP server exposing get_pool_types, get_pools, and check_contract_security tools
- Add unit tests, e2e tests, and JSON-RPC examples for the MCP server
- Credfeto.Defi.Storage: SQL Server storage layer with DACPAC schema and DBUp migrations
- Credfeto.Defi.ApiClients.DefiLlama.Tests with 100% code coverage
- Unit tests for Credfeto.Defi.ApiClients.CoinGecko to get 100% code coverage
- Unit tests for Credfeto.Defi.Services to achieve 100% code coverage
- Credfeto.Defi.ApiClients.GoPlus.Tests with 100% code coverage
- Default public RPC endpoints (drpc.org) for Ethereum, Arbitrum, Base, and BSC in appsettings.json
- Chainlink on-chain price feeds for stablecoin depeg detection (#254)
- Store Pendle markets in structured Pendle schema tables instead of the ApiCache JSON blob
- Store DefiLlama hacks in a structured DefiLlama.Hack table instead of an ApiCache JSON blob
- De.Fi Shield contract security data source (#250)
- `docs/api.http` — VS Code REST Client examples for all REST API endpoints and all five pool types
- `docker-compose.yml` — local deployment of the `defi` service with watchtower auto-updates
- docker.yml workflow builds the image and pushes `credfeto/defi:latest` on every push to main
- `DB_DIR` environment variable configures the SQLite cache path; `/app/data` in production
- Stablecoin depeg badges: warning for tokens more than 0.5% off their $1 peg, critical above 2%
- Depeg checking covers all pools via underlyingTokens; pools with any depeg alert are excluded
- CoinGecko stablecoins API service fetches paginated stablecoin prices, cached 1 hour in SQLite
- `DepegAlert` shared type exposing symbol, price, peg price, deviation and severity
- Depeg service provides stablecoin price map building and depeg threshold checks
- Exploit risk column: pools matched to DefiLlama hacks show an amber badge with incident details
- Project column links to the pool on its source platform (DefiLlama or Pendle)
- PR description template and automated workflow to initialise and update draft PR descriptions
- Auto-generate PR descriptions with GitHub Models (gpt-4o-mini) when the Description is empty
- Warm API cache on startup in the background; per-entry errors are logged and do not block startup
- Unit tests for Credfeto.Defi.Storage covering cache services, database validation and migrations
- Pools expose `accessInfo` (KYC, swap-to-exit, liquidity, lockup) and `contractAddresses`
- PoolAccessInfo record with KYC, swap, liquidity and lockup fields; null means unknown
- Firewall script opens Docker ports (8080/tcp, 8081/tcp+udp, 443/tcp+udp) for private networks
- Store DefiLlama pools in structured DefiLlama schema tables instead of ApiCache JSON (#382)
- Chainlink price feeds stored in a structured Chainlink.PriceFeed table instead of ApiCache JSON
- Store CoinGecko coin list in structured CoinGecko schema tables instead of ApiCache JSON (#386)
- Store CoinGecko stablecoins in structured CoinGecko schema instead of ApiCache JSON (#385)
- Honeypot.is security source cross-checks GoPlus per address via buy/sell simulation, cached 24h
- DefiLlama Stablecoins depeg source; price map merges Chainlink, DefiLlama, then CoinGecko (#253)
- Webacy risk data source for contract security (#251), merged with GoPlus and Honeypot.is

### Fixed
- Docker Dockerfile: consolidated consecutive RUN instructions to satisfy hadolint DL3059 rule
- SQL: FLOAT columns now use FLOAT(53) explicit precision to satisfy TSQLLint data-type-length rule
- Flaky CacheWarmerService test (#251)
- Database options are now validated at host start and read-only lookup tables are frozen
- Docker "cannot find module @shared" error: runtime @shared values moved into packages/server
- TypeScript strict-mode errors in packages/server fixed (index access, optional chaining, casts)
- Smaller Docker image: multi-stage build, production-only dependencies in the final image
- Docker build no longer copies the non-existent workspace-level node_modules directory
- Docker builder stage installs python3, make and g++ so better-sqlite3 compiles on Alpine
- SQL: apply SQLFluff formatting across all stored procedures and tables
- CI: checkout before local composite actions in on_new_pr.yml, fixing dependency PR build failures
- Suppress IL2104 trim warnings from Microsoft.Data.SqlClient during Native AOT publish
- Load optional appsettings-local.json in Program.cs so machine-local config overrides apply
- Read database config from DatabaseConfiguration section, matching the dbappsettings provisioning
- Fixed CHANGELOG.md missing Deprecated section header, which broke changelog lint
- Honeypot.is client propagates cancellation instead of logging it as a per-address failure
- Cache warmer freshness gate no longer wrongly skips re-fetches for storage-backed data sources
- ProxyResolverService resolves EIP-1967 beacon proxies to their implementation, not the beacon
- Dockerfile HEALTHCHECK points at /usr/src/app/Credfeto.Defi.Server instead of /app
- Docker Compose `defi` service loads settings from a `.env` file created from `.env.example`
- CoinGecko 403s fixed with an explicit User-Agent and optional API key; errors logged (#432)
- DefiLlama hacks with a null amount deserialise again; amount now nullable end to end (#433)
- CacheWarmerService logs per-entry warm-up failures and continues with remaining entries (#427)
- Test projects roll forward to the newest installed .NET runtime when only a newer one exists
- Docker runtime no longer fails on `husky: not found`; `prepare` skips without a .git directory
- Server 500s when DefiLlama hacks API returned HTTP 429; now degrades to an empty hack map

### Changed
- Bump electron-to-chromium from 1.5.330 to 1.5.331
- Bump node-releases from 2.0.36 to 2.0.37
- Bump @sinonjs/fake-timers from 15.2.1 to 15.3.0
- Bump ts-jest from 29.4.6 to 29.4.9
- Bump @emnapi/core from 1.9.1 to 1.9.2
- Server restructured into api/, db/, services/, utils/ and server/ directories
- Sorting by APY descending then TVL
- Replace react-scripts (CRA) and craco with Vite, eliminating webpack-dev-server deprecation warnings
- MCP server mounted on existing Fastify server at POST /mcp (Streamable HTTP, stateless)
- docker: build runs on all branches; push to registry only on main
- Simplified Dockerfile to single-stage runtime image; removed docker-entrypoint.sh
- Reorganised solution file into logical folders (Apis, MCP, Models, Server, Services, Storage)
- appsettings.json: set example SQL Server connection string for local development
- Updated Credfeto.Database.Source.Generation to 1.2.212.2281
- Updated MSBuild.Sdk.SqlProj to 4.3.0
- Updated FunFair.Test.Common from 6.2.25.2243 to 6.4.6.2749
- Updated FunFair.Test.Source.Generator from 6.2.25.2243 to 6.4.6.2749
- Updated Microsoft.Extensions.TimeProvider.Testing from 10.6.0 to 10.10.0
- Replaced xunit.v3.mtp-v2 (3.2.2) with xunit.v3.aot.mtp-v2 (4.0.1)
- Replaced xunit.v3.extensibility.core (3.2.2) with xunit.v3.extensibility.core.aot (4.0.1)
- Updated MSBuild.Sdk.SqlProj from 4.3.0 to 4.4.0
- Normalised MSBuild path separators to '/'
- SDK - Updated DotNet SDK to 11.0.100
- Docker runtime image moved to runtime-deps 11.0-resolute, and docs updated for .NET 11 (#443)
- Projects target .NET 11 with runtime-async; framework-supplied package references removed (#443)
- Updated Extensions.Http, AspNetCore.OpenApi and Extensions.Hosting.Systemd to 11.0.0 (#443)
- ApiCacheService.IsFreshAsync honours cancellation; CancellationToken.None uses documented (#454)
- RunAsync and VerifyAsync take a cancellation token; cancelling stops the server cleanly (#443)
- **Pool URL generation moved to server** — the `url` field is now computed in the API response
- **Persistent API cache** in SQLite survives restarts; data over 2 hours is always refetched
- Enable HTTP response caching (15s TTL, stale-while-revalidate) and brotli/gzip compression
- Server rewritten in .NET 10 (native AOT) on Kestrel with HTTP/1.1-3, replacing Node and nginx
- ContractSecurityInfo boolean fields changed from double? to bool?
- Updated Credfeto.Database.Interfaces and SqlServer to 1.2.212.2281 (SqlClient 7.0.1)
- Updated Microsoft.AspNetCore.OpenApi, Extensions.Http, Hosting, Logging and Options to 10.0.9
- Fixed pre-commit baseline: shellcheck suppression in `clean` and newlines in two csproj files
- Credfeto.Defi.Server test coverage raised to 100% via new Credfeto.Defi.Server.Composition project
- ContractSecurity cache moved to GoPlus.TokenSecurity (TVP sync, DateCreated/DateUpdated) (#387)
- Credfeto.Defi.Mcp unit test coverage raised to 100% via new Tests project (#355)
- Credfeto.Defi.ApiClients.Pendle unit test coverage raised to 100% via new Tests project (#359)
- Removed redundant binder source generator property from Credfeto.Defi.Server
- Watchtower removes old images after updates and uses a cron-style WATCHTOWER_SCHEDULE
- Server runtime image moved to Ubuntu 26.04 (resolute) with a digest pin and --self-test (#446)
- Store DefiLlama protocols in structured DefiLlama schema tables instead of ApiCache JSON (#384)
- **Server restructured** into api, db, services, utils and server layers (server does HTTP only)
- Bump caniuse-lite from 1.0.30001782 to 1.0.30001784
- Bump @emnapi/runtime from 1.9.1 to 1.9.2

### Deprecated
### Removed
- Removed husky pre-commit hooks
- Client package and nginx — server handles TLS directly via self-signed cert on port 443
- Credfeto.Defi.Database: SQLite cache replaced by SQL Server storage

### Deployment Changes
- `better-sqlite3` added as a server dependency (requires native build tools)

<!--
Releases that have at least been deployed to staging, BUT NOT necessarily released to live.  Changes should be moved from [Unreleased] into here as they are merged into the appropriate release branch
-->

## [0.0.0] - Project created