# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

<!--
Please ADD ALL Changes to the UNRELEASED SECTION and not a specific release
-->

## [Unreleased]
### Security
- Docker - move the runtime image to distroless cc-debian13 with ICU, pinned by digest - #476
### Added
- **`docs/api.http`** - VS Code REST Client examples for all REST API endpoints and pool types

- **`docker-compose.yml`** - local deployment config for the `defi` service plus `watchtower`
- **GitHub Actions docker.yml workflow** - builds and pushes `credfeto/defi:latest` on push to `main`
- **`DB_DIR` environment variable** - makes the SQLite cache database path configurable

- **Stablecoin depeg monitoring** - stablecoin pools show ⚠️ (>0.5%) or 🚨 (>2%) depeg badges
- **Depeg check extended to all pools via underlyingTokens** - pools with any depeg alert are excluded
- **CoinGecko stablecoins API service** - fetches all stablecoin prices, cached in SQLite for 1 hour
- **`DepegAlert` shared type** - new interface in `@shared` describing a token's depeg status
- **Depeg service** - `depeg.service.ts` for symbol-to-price lookup and threshold evaluation
- **Data source column** - each pool row now shows whether data originates from DefiLlama or Pendle
- **Exploit risk column** - pools matched against DefiLlama hacks show a ⚠️ badge and incident details
- **Protocol page links** - the Project column links to the pool on its source platform
- **`HackInfo` shared type** - new interface in `@shared` for exploit incident data
- JSON Schema validation and response serialization for all Fastify API routes via schemas.ts
- GitHub Actions CI workflows for tests, build, and code quality checks
- PR description template and workflow to initialize and update draft pull request descriptions
- Auto-generate empty PR descriptions using GitHub Models API (gpt-4o-mini), refreshed on new commits
- Warm API cache on startup - missing or stale entries are fetched in the background without blocking
- Add MCP server exposing get_pool_types, get_pools, and check_contract_security tools
- Add unit tests, e2e tests, and JSON-RPC examples for the MCP server
- Credfeto.Defi.Storage: SQL Server storage layer with DACPAC schema and DBUp migrations
- Unit tests for Credfeto.Defi.Storage services, migrations and StorageSetup DI
- Credfeto.Defi.ApiClients.DefiLlama.Tests with 100% code coverage
- Unit tests for Credfeto.Defi.ApiClients.CoinGecko to get 100% code coverage
- Unit tests for Credfeto.Defi.Services to achieve 100% code coverage
- Credfeto.Defi.ApiClients.GoPlus.Tests with 100% code coverage
- Pools expose `accessInfo` (KYC, exit, liquidity, lockup) and `contractAddresses` via REST and MCP
- PoolAccessInfo record type: KYC, exit, liquidity and lockup fields; `null` means unknown
- Firewall script to open Docker ports for private networks using firewall-cmd
- Default public RPC endpoints (drpc.org) for Ethereum, Arbitrum, Base, and BSC in appsettings.json
- Chainlink on-chain price feeds for stablecoin depeg detection (#254)
- Store DefiLlama pools in structured `DefiLlama` schema tables replacing ApiCache JSON blob (#382)
- Chainlink price feeds now stored in a structured Chainlink.PriceFeed SQL table instead of ApiCache
- Store Pendle markets in structured Pendle schema tables instead of the ApiCache JSON blob
- Store CoinGecko coin list in structured CoinGecko schema tables replacing ApiCache JSON blob (#386)
- Store CoinGecko stablecoins in structured CoinGecko schema replacing ApiCache JSON blob (#385)
- Store DefiLlama hacks in a structured DefiLlama.Hack table instead of an ApiCache JSON blob
- Honeypot.is contract security data source - cross-checks GoPlus results via buy/sell simulation
- DefiLlama Stablecoins data source for depeg monitoring, merged with Chainlink/CoinGecko (#253)
- Webacy risk data source for contract security (#251), merged with GoPlus and Honeypot.is results

### Fixed
- Docker container "cannot find module @shared" runtime error, fixed by restructuring shared types
- Docker runtime stage no longer errors with `sh: husky: not found`; `prepare` skips it without `.git`
- TypeScript strict mode errors in `packages/server`
- Server endpoints returning 500 when the DefiLlama hacks API was rate limited (HTTP 429)
- Reduced Docker image size using a multi-stage build and production-only dependencies
- Docker build: removed copy of non-existent workspace-level node_modules directory
- Docker Dockerfile: consolidated consecutive RUN instructions to satisfy hadolint DL3059 rule
- Docker builder stage installs python3, make, and g++ so better-sqlite3 compiles on Alpine
- SQL: FLOAT columns now use FLOAT(53) explicit precision to satisfy TSQLLint data-type-length rule
- SQL: apply SQLFluff formatting across all stored procedures and tables
- CI: added checkout step before local composite actions in on_new_pr.yml to fix dependency PR builds
- Suppress IL2104 trim warnings from Microsoft.Data.SqlClient and dependencies in Native AOT publish
- Load optional appsettings-local.json in Program.cs so machine-local config overrides are picked up
- Read database config from DatabaseConfiguration section, matching the dbappsettings script
- Fixed CHANGELOG.md missing the required Deprecated section header, which failed changelog lint
- Honeypot.is client no longer swallows cancellation; a cancelled fetch now propagates immediately
- Cache warmer freshness gate no longer wrongly skips re-fetches for storage-backed data sources
- ProxyResolverService now resolves EIP-1967 beacon proxies to their implementation
- Dockerfile HEALTHCHECK now points at /usr/src/app/Credfeto.Defi.Server instead of /app
- Docker Compose `defi` service now loads settings from a `.env` file (see `.env.example`)
- CoinGecko requests failing with 403 Forbidden - now send a User-Agent and optional API key (#432)
- DefiLlama hacks with a null amount no longer break deserialisation (#433)
- Flaky CacheWarmerService test (#251)
- CacheWarmerService logs per-entry warm-up failures and continues with the remaining entries (#427)
- Test projects roll forward to the newest installed .NET runtime
- Database options are now validated at host start and read-only lookup tables are frozen

### Changed
- Bump electron-to-chromium from 1.5.330 to 1.5.331
- Bump node-releases from 2.0.36 to 2.0.37
- Bump @sinonjs/fake-timers from 15.2.1 to 15.3.0
- Bump ts-jest from 29.4.6 to 29.4.9
- Bump @emnapi/core from 1.9.1 to 1.9.2
- Bump @emnapi/runtime from 1.9.1 to 1.9.2
- Bump caniuse-lite from 1.0.30001782 to 1.0.30001784
- **Server restructured** into distinct layers:
  - `api/` - third-party API clients (DefiLlama pools and hacks, Pendle markets)
  - `db/` - SQLite persistent cache (`cache.db.ts`) via `better-sqlite3`
  - `services/` - business logic (`pools.service.ts`, `hacks.service.ts`, `pool-url.service.ts`)
  - `utils/` - shared utilities (`slug.utils.ts`)
  - `server/` - HTTP routing only (`server-fastify.ts`)
- **Pool URL generation moved to server** - the `url` field is computed in `pool-url.service.ts`
- **Persistent API cache** - third-party data is cached in SQLite and survives server restarts
- Sorting by APY descending then TVL
- Enable HTTP response caching (15s TTL, stale-while-revalidate) and brotli/gzip via @fastify/compress
- Replace react-scripts (CRA) and craco with Vite, eliminating webpack-dev-server deprecation warnings
- MCP server mounted on existing Fastify server at POST /mcp (Streamable HTTP, stateless)
- docker: build runs on all branches; push to registry only on main
- Server rewritten in .NET 10 (native AOT) - ASP.NET Core/Kestrel replaces Node.js, nginx, client
- Simplified Dockerfile to single-stage runtime image; removed docker-entrypoint.sh
- Reorganised solution file into logical folders (Apis, MCP, Models, Server, Services, Storage)
- ContractSecurityInfo boolean fields changed from double? to bool?
- appsettings.json: set example SQL Server connection string for local development
- Updated Credfeto.Database.Interfaces, Credfeto.Database.SqlServer to 1.2.212.2281
- Updated Credfeto.Database.Source.Generation to 1.2.212.2281
- Updated Microsoft.AspNetCore.OpenApi, Microsoft.Extensions.* packages to 10.0.9
- Updated MSBuild.Sdk.SqlProj to 4.3.0
- Fixed pre-commit baseline violations in the `clean` script and two csproj files
- Increased Credfeto.Defi.Server's coverage to 100% via a new Credfeto.Defi.Server.Composition project
- Moved the ContractSecurity cache table to GoPlus.TokenSecurity with a TVP sync procedure (#387)
- Store DefiLlama protocols in structured DefiLlama schema tables replacing ApiCache JSON blob (#384)
- Increase unit test coverage for Credfeto.Defi.Mcp to 100% via new Credfeto.Defi.Mcp.Tests (#355)
- Increase unit test coverage for Credfeto.Defi.ApiClients.Pendle to 100% via new tests (#359)
- Updated FunFair.Test.Common from 6.2.25.2243 to 6.4.6.2749
- Updated FunFair.Test.Source.Generator from 6.2.25.2243 to 6.4.6.2749
- Updated Microsoft.Extensions.TimeProvider.Testing from 10.6.0 to 10.10.0
- Replaced xunit.v3.mtp-v2 (3.2.2) with xunit.v3.aot.mtp-v2 (4.0.1)
- Replaced xunit.v3.extensibility.core (3.2.2) with xunit.v3.extensibility.core.aot (4.0.1)
- Updated MSBuild.Sdk.SqlProj from 4.3.0 to 4.4.0
- Normalised MSBuild path separators to '/'
- Removed redundant EnableMicrosoftExtensionsConfigurationBinderSourceGenerator property
- Docker Compose watchtower removes old images after updating and uses cron-style WATCHTOWER_SCHEDULE
- Server Docker runtime image moved to Ubuntu 26.04, with a --self-test build step (#446)
- Projects now target .NET 11 with runtime-async; shared-framework package references removed (#443)
- Microsoft.Extensions.Http, Microsoft.AspNetCore.OpenApi and Hosting.Systemd updated to 11.0.0 (#443)
- Docker runtime image moved to runtime-deps 11.0-resolute, and docs updated for .NET 11 (#443)
- ApiCacheService.IsFreshAsync now takes and honours a cancellation token (#454)
- Server entry points now take a cancellation token; cancelling it stops the server cleanly (#443)
- SDK - Updated DotNet SDK to 11.0.101
- Updated MSBuild.Sdk.SqlProj from 4.4.0 to 5.0.0, fixing the SQLPROJ0002 build error

### Deprecated
### Removed
- Removed husky pre-commit hooks
- Client package and nginx - server handles TLS directly via self-signed cert on port 443
- Credfeto.Defi.Database: SQLite cache replaced by SQL Server storage

### Deployment Changes
- `better-sqlite3` added as a server dependency (requires native build tools)

<!--
Releases that have at least been deployed to staging, BUT NOT necessarily released to live.  Changes should be moved from [Unreleased] into here as they are merged into the appropriate release branch
-->

## [0.0.0] - Project created