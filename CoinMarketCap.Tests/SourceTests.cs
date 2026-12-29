extern alias Listings;

namespace CoinMarketCap.Tests;

using System.Globalization;
using CoinMarketCap.Shared;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Skyline.DataMiner.Analytics.GenericInterface;
using Skyline.DataMiner.Net.Messages;

[TestClass]
public sealed class SourceTests
{
    [TestMethod]
    public void BothSourcesCanBeCreatedWithoutConstructorInjection()
    {
        IGQIDataSource categories = new CategoriesSource();
        IGQIDataSource listings = new Listings::CoinMarketCap.LatestListingsSource();

        Assert.IsInstanceOfType<IGQIOnInit>(categories);
        Assert.IsInstanceOfType<IGQIOnInit>(listings);
        Assert.HasCount(10, categories.GetColumns());
        Assert.HasCount(12, listings.GetColumns());
        Assert.HasCount(1, ((IGQIInputArguments)categories).GetInputArguments());
        Assert.ThrowsExactly<InvalidOperationException>(() => categories.GetNextPage(null));
    }

    [TestMethod]
    public void PublicSourcesReadTheirOwnTableAndPreserveValues()
    {
        var fixture = new TransportFixture();
        fixture.Rows[1100] = new[] { new object[] { "defi", "DeFi", "Finance", 0d, null, 2d, -3d } };
        fixture.Rows[1000] = new[] { new object[] { "1", "Bitcoin", "BTC", 1d, "1234.5", null, 2d, "-2.25", "2026-12-14T00:00:00Z" } };
        var categories = new CategoriesSource(fixture.Send);
        var listings = new Listings::CoinMarketCap.LatestListingsSource(fixture.Send);

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
            var category = categories.GetNextPage(null);
            var listing = listings.GetNextPage(null);

            Assert.IsFalse(category.HasNextPage);
            Assert.IsFalse(listing.HasNextPage);
            CollectionAssert.AreEqual(
                new object[] { 1, 2, "Cache", "defi", "DeFi", "Finance", 0d, null, 2d, -3d },
                category.Rows.Single().Cells.Select(c => c.Value).ToArray());
            CollectionAssert.AreEqual(
                new object[] { 1, 2, "Cache", "1", "Bitcoin", "BTC", 1d, 1234.5d, null, 2d, -2.25d, "2026-12-14T00:00:00Z" },
                listing.Rows.Single().Cells.Select(c => c.Value).ToArray());
            CollectionAssert.AreEqual(new[] { 1100, 1000 }, fixture.ReadTables);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [TestMethod]
    [DataRow(0, false)]
    [DataRow(500, false)]
    [DataRow(501, false)]
    [DataRow(1000, false)]
    [DataRow(0, true)]
    [DataRow(500, true)]
    [DataRow(501, true)]
    [DataRow(1000, true)]
    public void PagingCompletesWithoutDroppingOrRepeatingRows(int count, bool listings)
    {
        var fixture = new TransportFixture();
        fixture.Rows[listings ? 1000 : 1100] = Enumerable.Range(0, count)
            .Select(i => CachedRow(i.ToString(CultureInfo.InvariantCulture), listings)).ToArray();
        var source = CreateSource(fixture, listings);
        var keys = new List<string>();
        GQIPage page;
        do
        {
            page = source.GetNextPage(null);
            Assert.IsLessThanOrEqualTo(500, page.Rows.Length);
            keys.AddRange(page.Rows.Select(r => r.Key));
            Assert.IsLessThanOrEqualTo(count, keys.Count);
        }
        while (page.HasNextPage);

        Assert.HasCount(count, keys.Distinct().ToArray());
        Assert.IsEmpty(source.GetNextPage(null).Rows);
        Assert.HasCount(1, fixture.ReadTables);
        ((IGQIOnDestroy)source).OnDestroy(null);
        Assert.ThrowsExactly<ObjectDisposedException>(() => source.GetNextPage(null));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void PreparationIsLazyAndRefreshReadsCurrentCache(bool listings)
    {
        var fixture = new TransportFixture();
        fixture.Rows[listings ? 1000 : 1100] = new[] { CachedRow("old", listings) };
        var source = CreateSource(fixture, listings);
        source.GetColumns();
        ((IGQIInputArguments)source).GetInputArguments();
        ((IGQIOnPrepareFetch)source).OnPrepareFetch(null);
        Assert.AreEqual(0, fixture.Calls);
        Assert.AreEqual("old", source.GetNextPage(null).Rows.Single().Cells[3].Value);

        fixture.Rows[listings ? 1000 : 1100] = new[] { CachedRow("new", listings) };
        ((IGQIOnPrepareFetch)source).OnPrepareFetch(null);
        Assert.AreEqual("new", source.GetNextPage(null).Rows.Single().Cells[3].Value);
    }

    [TestMethod]
    public void TargetedSelectionValidatesFilterBeforeSendingAndExcludesOtherElements()
    {
        var fixture = new TransportFixture();
        fixture.Rows[1100] = new[] { Category("id") };
        var query = new SourceQuery(TableSchema.Categories);
        query.Initialize(fixture.Send, null);
        Assert.ThrowsExactly<ArgumentException>(() => query.Configure("bad"));
        Assert.AreEqual(0, fixture.Calls);

        query.Configure("1/2");
        Assert.HasCount(1, query.Next().Rows);
        Assert.AreEqual(1, fixture.LastSelection.DataMinerID);
        Assert.AreEqual(2, fixture.LastSelection.ElementID);
        query.Configure("1/99");
        Assert.ThrowsExactly<InvalidOperationException>(() => query.Next());
    }

    [TestMethod]
    public void KeysRemainUniqueAcrossElementsWithSameRowId()
    {
        var fixture = new TransportFixture();
        fixture.Elements = new[] { TransportFixture.Element(12, 3), TransportFixture.Element(1, 23) };
        fixture.Rows[1100] = new[] { Category("same/id:") };
        var page = new CategoriesSource(fixture.Send).GetNextPage(null);

        Assert.HasCount(2, page.Rows);
        Assert.AreEqual(1, page.Rows[0].Cells[0].Value);
        Assert.AreNotEqual(page.Rows[0].Key, page.Rows[1].Key);
    }

    [TestMethod]
    public void ProductionMustResolveToSupportedVersionBeforeReadingTables()
    {
        var fixture = new TransportFixture();
        fixture.Elements = new[] { TransportFixture.Element(1, 2, "Production") };
        fixture.Rows[1100] = new[] { Category("id") };
        Assert.HasCount(1, new CategoriesSource(fixture.Send).GetNextPage(null).Rows);

        fixture.ProductionVersion = "1.0.0.2";
        fixture.ReadTables.Clear();
        Assert.ThrowsExactly<InvalidOperationException>(() => new CategoriesSource(fixture.Send).GetNextPage(null));
        Assert.IsEmpty(fixture.ReadTables);
    }

    [TestMethod]
    public void WrongProtocolAndFailedTransportAreErrorsRatherThanEmptySuccess()
    {
        var fixture = new TransportFixture();
        fixture.Elements = new[] { TransportFixture.Element(1, 2) };
        fixture.Elements[0].Protocol = "Other";
        var query = new SourceQuery(TableSchema.Categories);
        query.Initialize(fixture.Send, null);
        query.Configure("1/2");
        Assert.ThrowsExactly<InvalidOperationException>(() => query.Next());

        var source = new CategoriesSource(_ => throw new InvalidOperationException("private transport details"));
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => source.GetNextPage(null));
        Assert.DoesNotContain("private", error.Message);
        Assert.ThrowsExactly<InvalidOperationException>(() => source.GetNextPage(null));
    }

    [TestMethod]
    public void MalformedTableCellsAndDuplicateIdsFailTheExecution()
    {
        foreach (var rows in new[]
        {
            new[] { Category("same"), Category("same") },
            new[] { Category("") },
            new[] { new object[] { "id", "n", "t", "NaN", null, null, null } },
            new[] { new object[] { "id", "too short" } },
        })
        {
            var fixture = new TransportFixture();
            fixture.Rows[1100] = rows;
            Assert.ThrowsExactly<InvalidOperationException>(() => new CategoriesSource(fixture.Send).GetNextPage(null));
        }

        Assert.ThrowsExactly<InvalidOperationException>(() => TableResponse.Read(new ParameterValue("not a table")));
        var unequalColumns = TransportFixture.ArrayValue(new[]
        {
            TransportFixture.ArrayValue(new[] { TransportFixture.ArrayValue(new[] { new ParameterValue("id") }) }),
            TransportFixture.ArrayValue(Array.Empty<ParameterValue>()),
        });
        Assert.ThrowsExactly<InvalidOperationException>(() => TableResponse.Read(unequalColumns));
    }

    private static object[] Category(string id) => new object[] { id, "Name", "Title", 1d, null, 2d, -3d };

    private static object[] CachedRow(string id, bool listings) => listings
        ? new object[] { id, "Bitcoin", "BTC", 1d, null, 2d, 3d, -4d, "2026-12-14T00:00:00Z" }
        : Category(id);

    private static IGQIDataSource CreateSource(TransportFixture fixture, bool listings) => listings
        ? (IGQIDataSource)new Listings::CoinMarketCap.LatestListingsSource(fixture.Send)
        : new CategoriesSource(fixture.Send);
}
