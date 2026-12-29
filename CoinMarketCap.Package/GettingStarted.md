# CoinMarketCap solution

Open `CoinMarketCap\CoinMarketCap.sln`, not the original solution in the repository
root. This is a separate replacement based on the GQI and installation patterns
in TLRN-GQIDS-MAM-Offload.

## Projects

- `CoinMarketCap.Package`: the installation entry point and the only `.dmapp`.
- `CoinMarketCap.Categories`: the categories GQI library.
- `CoinMarketCap.LatestListings`: the latest listings GQI library.
- `CoinMarketCap.Tests`: offline regression tests; not installed.

`Shared\Shared.projitems` compiles the table-reading and paging helpers into each
GQI library. The package explicitly includes only the two source projects.

## Build and test

From the repository root, with the .NET SDK and .NET Framework 4.8 targeting pack:

```powershell
dotnet test CoinMarketCap\CoinMarketCap.Tests\CoinMarketCap.Tests.csproj --warnaserror -p:GenerateDataMinerPackage=false
dotnet build CoinMarketCap\CoinMarketCap.sln -c Release --warnaserror
```

The package is written to
`CoinMarketCap\CoinMarketCap.Package\bin\Release\net48\DataMinerBuild\CoinMarketCap.Package.1.0.0.dmapp`.
Do not install the older packages produced by the original root solution.

## Install and query

Install the single `CoinMarketCap.Package.1.0.0.dmapp` on DataMiner 10.6.6 or later.
The installer deploys both Automation libraries; it does not provision a connector
or element.

The system must already have accessible elements running **Exercise HTTP
CoinMarketCap**, version **1.0.0.1**, or **Production** resolving to that version.
The connector must populate table **1100** (categories) and **1000** (listings).

In the GQI query editor, select **Get ad hoc data** and choose:

- **CoinMarketCap - Cached categories**
- **CoinMarketCap - Cached latest listings**

Leave **Element (agentId/elementId)** empty to read all matching accessible elements,
or enter a canonical positive ID such as `123/456` to select one. A targeted
missing/inaccessible element is an error; no matching elements in an unfiltered
query produces an empty result.

Both sources prepend `AgentId`, `ElementId`, and `ElementName`. Numeric values use
invariant conversion, unavailable values remain null, and pages contain at most
500 rows. Refresh starts a new read of the cached tables. There are no direct
CoinMarketCap API calls or credentials.

## Runtime contract

The source projects deliberately match the supplied reference's legacy
`Skyline.DataMiner.Analytics.GenericInterface` contract:
public parameterless activation, `IGQIOnInit`, and `args.DMS.SendMessages`.
They do not use Core GQI constructor injection. Each XML definition enables
precompilation and declares a distinct, dot-free library name.

The package entry point uses `Install(IEngine, AppInstallContext)` with
`AutomationEntryPointType.Types.InstallAppPackage` and `InstallDefaultContent()`.

Offline tests and package inspection do not prove host discovery or permissions.
On the target, confirm both scripts under the CoinMarketCap Automation folder,
both source names in GQI, queries against populated tables, and refresh/paging.
If a query fails, check GQI logs and the executing user's element permissions.
The older sources are not removed automatically; existing queries require manual
selection of these new source identities.
