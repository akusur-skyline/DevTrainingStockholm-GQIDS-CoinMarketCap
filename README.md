# CoinMarketCap cached-data GQI sources

Two **Core GQI** ad hoc data sources read cached DataMiner tables; neither calls
CoinMarketCap nor needs an API key:

| UI name | Class | Table |
|---|---|---|
| CoinMarketCap - Latest cryptocurrency listings | `CoinMarketCapDataSources.LatestListings` | 1000 |
| CoinMarketCap - Categories | `CoinMarketCapDataSources.Categories` | 1100 |

Both use Automation script/library identity **CoinMarketCapDataSources**.
The SDK-scaffolded XML retains `preCompile=true` and a dot-free `libraryName`.
Changing script, library, or class names breaks existing query references.

## Supported environment and packages

- Baseline: **DataMiner 10.6.9 [CU0] and DataMiner Web 10.6.9 [CU0]**, the first versions that inject
  `IGQIDMSInterface` into the data source constructors; **GQI DxM must be enabled**. No legacy SLAnalyticsTypes runtime support.
- .NET Framework 4.8, **AnyCPU** (the SDK defaults to x86, unsuitable for GQI DxM).
- Official `Skyline.DataMiner.Sdk` **2.7.0**; original project template:
  `dataminer-gqi-ad-hoc-data-source-project`.
- `Skyline.DataMiner.Core.GQI.Extensions` **1.3.0**, the API version that matches that baseline.
- `Skyline.DataMiner.Core.DataMinerSystem.Common` **1.2.1.3**.
- Skyline C# analyzer **2.2.0**, SecureCoding analyzer **3.0.1**.
- No Automation API package or namespace is used. Core GQI transitively uses
  the official SLNetTypes package; this is not the legacy GQI API.
  IDms Common 1.2.1.3 transitively retains Dev.Common 10.4.0.24 reference
  assemblies; the scaffold's direct Dev.Common and SLAnalyticsTypes references
  were removed. The deployed GQI source and library references use Core GQI only.

The [Core API documentation](https://aka.dataminer.services/GQI-extension-API)
and [package compatibility matrix](https://www.nuget.org/packages/Skyline.DataMiner.Core.GQI.Extensions/1.3.0)
establish this baseline. Do not upgrade the GQI package without checking the matrix.

## Inputs and selection

The sole optional string argument is **Element (agentId/elementId)**.

- Empty/whitespace: read all visible elements whose protocol name is exactly
  `Exercise HTTP CoinMarketCap`.
- `123/456`: read that element only. Leading/trailing whitespace is accepted;
  IDs must be positive canonical integers. Names, signs, zero, leading zeroes,
  internal spaces, and multiple pairs are rejected before retrieval.
- **Only protocol version `1.0.0.1` is supported**, not a prefix or range.
  `Production` is resolved through `IDms.GetProtocol(...).ReferencedVersion`.
  Unresolved aliases and other versions fail explicitly before their table is read.
- A selected element using another protocol, missing/inaccessible elements,
  failed table reads, duplicate row IDs, invalid numbers, and malformed rows
  fail the query; there is no silent per-element skip or fabricated success.
  Non-matching protocols are intentionally excluded in all-elements mode.

## Output contract and PIDs

Both sources prepend `AgentId` (integer), `ElementId` (integer), and
`ElementName` (string). Remaining columns follow connector table order:

| Listings PID | Output column | GQI type |
|---|---|---|
| 1001 | Id | string |
| 1002 | Name | string |
| 1003 | Symbol | string |
| 1004 | Rank | double |
| 1005 | PriceUsd | double |
| 1006 | MarketCapUsd | double |
| 1007 | Volume24hUsd | double |
| 1008 | Change24hPercent | double |
| 1009 | LastUpdated | string (cached ISO timestamp, unchanged) |

| Categories PID | Output column | GQI type |
|---|---|---|
| 1101 | Id | string |
| 1102 | Name | string |
| 1103 | Title | string |
| 1104 | TokenCount | double |
| 1105 | MarketCapUsd | double |
| 1106 | Volume24hUsd | double |
| 1107 | Change24hPercent | double |

Mapping is tied to these ordered layouts in protocol **1.0.0.1**. Missing numeric
cells (`null`, `DBNull`, empty/whitespace) stay **null**, never zero. Genuine
zeroes and negative changes are preserved. Numeric text uses invariant culture;
malformed/non-finite values fail rather than becoming zero. The library does not
guess connector-specific numeric sentinels. IDs must be nonempty strings.

Keys are `agentId/elementId/tablePid/idLength:rawId`, e.g.
`123/456/1000/1:1`. Including numeric element identity, table PID, and the complete
length-prefixed ID makes keys deterministic and collision-safe even when IDs
contain separators. Element renames do not change keys.

## Lifecycle and paging patterns

- `IGQIDMSInterface` constructor injection is supported from DataMiner 10.6.9.
  The constructor only stores access; `GetColumns`, argument discovery, and
  prepare-fetch perform **no DataMiner retrieval**. No `OnInit` is needed.
- The first `GetNextPage` obtains the query-user connection and calls the
  official typed [`IConnection.GetDms()` extension](https://docs.dataminer.services/develop/api/types/Skyline.DataMiner.Core.DataMinerSystem.Common.ConnectionInterfaceExtensions.GetDms.html).
  There is no raw SLNet message construction or reflection-based dispatch.
- `IDms.GetElements` discovers once (or `GetElement` for a filter); elements are
  sorted by numeric agent/element ID. `GetTable(tablePid).GetRows()` retrieves
  one complete element table at a time; rows are sorted by ordinal string ID.
- GQI pages contain at most **500 rows**, with one-row lookahead to report exact
  `HasNextPage`. Empty tables and exact multiples terminate correctly.
  Lookahead can read the next element table at a page boundary. This is lazy
  **result paging**, not server-side DataMiner table pagination.
- Prepare-fetch resets the cursor; destroy disposes it without disposing the
  host-owned connection. State-changing lifecycle operations are serialized.
  Any retrieval/mapping failure makes that execution terminal until refresh.

This is not a DMS-wide atomic snapshot: each element table is read when needed.
Data can therefore have different collection times across elements. Memory is
bounded by the discovered element list, the current complete table, and a page;
very large tables still require a complete `GetRows` response. No subscriptions,
background polling, updates, or persistent cross-query cache are implemented.

## Build, offline tests, and local package

Use a Windows .NET SDK with .NET Framework 4.8 reference assemblies/runtime.
From this repository:

```powershell
dotnet restore SLC-GQIDS-TrainingExerciseCoinMarketCap.sln
dotnet test CoinMarketCapDataSources.Tests\CoinMarketCapDataSources.Tests.csproj --warnaserror -p:GenerateDataMinerPackage=false --collect:"XPlat Code Coverage"
dotnet build SLC-GQIDS-TrainingExerciseCoinMarketCap.sln -c Release --warnaserror
dotnet format SLC-GQIDS-TrainingExerciseCoinMarketCap.sln --verify-no-changes --no-restore
```

`GenerateDataMinerPackage=true` makes the official SDK build create:

```text
CoinMarketCapDataSources\bin\Release\net48\DataMinerBuild\CoinMarketCapDataSources.1.0.0.dmapp
```

**Do not run `dotnet publish` for local packaging** with SDK 2.7.0: its `Publish`
target is a **Catalog upload**, not a local-only publish. It requires separate
Catalog metadata, credentials, and explicit publication approval. SDK build is
the verified local-only packaging path. No custom archive packager is needed.
Build/test artifacts and coverage are ignored by Git.

Tests use MSTest **4.0.2**, Moq **4.20.72**, and coverlet collector **6.0.4**.
They exercise mapping, filter validation, paging boundaries, finite completion,
typed IDms adapter behavior, Production resolution, multi-element keys,
failure propagation, lazy connection creation, refresh, and cleanup, entirely
with offline fakes. They do **not** connect to any DMA.

## Install and use in GQI

1. Have an authorized administrator install the built `.dmapp` on a compatible
   training DataMiner system using the normal DataMiner package installation flow.
2. Ensure protocol `Exercise HTTP CoinMarketCap` **1.0.0.1** is installed and
   the intended elements are running and have polled valid cached data.
3. In Dashboards or a Low-Code App, create a query, choose **Get ad hoc data**
   (or **Get custom data**), then select one of the two source names above.
4. Optionally enter `agentId/elementId`; leave empty for all visible matching
   elements. Display rows in a table; sort/filter/group via normal GQI operators.
   For example, sort listings by Rank or aggregate MarketCapUsd by ElementName.
5. Refresh the query to read the current DataMiner cache. This does not trigger
   an upstream CoinMarketCap poll.

The query executes through the GQI-supplied user-scoped connection: the user
needs permission to execute/use the source and read the selected elements and
parameters. This library does not elevate privileges, impersonate another
account, or bypass DataMiner security. All-elements mode can only discover
what DataMiner exposes to that user; it cannot report hidden elements.
Check permissions, element state, connector version, and GQI logs on failures.
Top-level errors contain bounded context rather than raw transport details;
underlying exceptions are retained for diagnostic logging.

## Verification still required on DataMiner

**Pending: deployed source discovery and live GQI query verification.** No DMA,
credentials, or QAOps target were available. Local tests/build/package creation
do not establish host discovery, actual connector values, permission enforcement,
or real multi-page query behavior.

On an approved QAOps/compatible system, verify both source identities, argument
validation, column types/PIDs, empty and >500-row results, two elements sharing
the same coin/category IDs, null numeric cells, supported/unsupported Production
aliases, unauthorized/stopped elements, refresh, and failure visibility. No live
runtime certification is claimed.

Reference:
[Retrieving DataMiner data from Core GQI](https://docs.dataminer.services/develop/devguide/GQI_Extensions/GQI_Extensions_Retrieving_Data_From_DataMiner.html).
