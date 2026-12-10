namespace CoinMarketCapDataSources.Tests;

using System;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class MappingTests
{
    [TestMethod]
    public void ListingsPreserveIdentityColumnOrderNullsAndIsoTimestamp()
    {
        var element = new ElementIdentity(12, 34, "Cache");
        object[] values = { "bitcoin", "Bitcoin", "BTC", 1, "1234.5", null, DBNull.Value, "-2.25", "2026-11-09T12:00:00Z" };
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
            var row = TableSchema.Listings.Map(element, values);
            CollectionAssert.AreEqual(
                new object[] { 12, 34, "Cache", "bitcoin", "Bitcoin", "BTC", 1d, 1234.5d, null, null, -2.25d, "2026-11-09T12:00:00Z" },
                row.Cells.Select(c => c.Value).ToArray());
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [TestMethod]
    public void CategoriesMapAllFieldsAndKeepGenuineZero()
    {
        object[] values = { "defi", "DeFi", "Decentralized Finance", 0d, 200d, 300d, -4d };
        var row = TableSchema.Categories.Map(new ElementIdentity(1, 2, "Cache"), values);
        CollectionAssert.AreEqual(new object[] { 1, 2, "Cache", "defi", "DeFi", "Decentralized Finance", 0d, 200d, 300d, -4d }, row.Cells.Select(c => c.Value).ToArray());
    }

    [TestMethod]
    public void KeysAreStableAndCannotCollideAcrossElementsTablesOrDelimiterBearingIds()
    {
        object[] values = { "a/b:1", "Name", "Title", 1d, 2d, 3d, 4d };
        var first = TableSchema.Categories.Map(new ElementIdentity(1, 23, "A"), values);
        var repeated = TableSchema.Categories.Map(new ElementIdentity(1, 23, "Renamed"), values);
        var other = TableSchema.Categories.Map(new ElementIdentity(12, 3, "A"), values);
        Assert.AreEqual(first.Key, repeated.Key);
        Assert.AreNotEqual(first.Key, other.Key);
        Assert.AreNotEqual(first.Key, TableSchema.Categories.Map(new ElementIdentity(1, 23, "A"), new object[] { "a", "Name", "Title", 1d, 2d, 3d, 4d }).Key);
        var listing = TableSchema.Listings.Map(new ElementIdentity(1, 23, "A"), new object[] { "a/b:1", "Name", "Symbol", 1d, 2d, 3d, 4d, 5d, null });
        Assert.AreNotEqual(first.Key, listing.Key);
    }

    [TestMethod]
    public void EmptyNumericCellsRemainNullWithoutConfusingZeroOrNegativeChange()
    {
        var row = TableSchema.Categories.Map(new ElementIdentity(1, 2, "Cache"), new object[] { "id", "n", "t", "", "  ", 0, -1.5d });
        CollectionAssert.AreEqual(new object[] { null, null, 0d, -1.5d }, row.Cells.Skip(6).Select(c => c.Value).ToArray());
    }

    [TestMethod]
    public void MalformedRowsAndNonFiniteNumbersFailRatherThanInventValues()
    {
        var identity = new ElementIdentity(1, 2, "Cache");
        foreach (var value in new object[] { "bad", "1,23", double.NaN, double.PositiveInfinity, true })
        {
            Assert.ThrowsExactly<InvalidOperationException>(() => TableSchema.Categories.Map(identity, new[] { "id", "n", "t", value, null, null, null }));
        }

        Assert.ThrowsExactly<InvalidOperationException>(() => TableSchema.Categories.Map(identity, new object[] { "short" }));
        Assert.ThrowsExactly<InvalidOperationException>(() => TableSchema.Categories.Map(identity, new object[] { "", "n", "t", null, null, null, null }));
    }

    [TestMethod]
    public void OptionalFilterRequiresPositiveCanonicalAgentAndElementIds()
    {
        Assert.IsNull(ElementFilter.Parse(null));
        Assert.IsNull(ElementFilter.Parse("  "));
        var filter = ElementFilter.Parse(" 12/34 ");
        Assert.AreEqual(12, filter.AgentId);
        Assert.AreEqual(34, filter.ElementId);
        foreach (var invalid in new[] { "1", "1/2/3", "0/2", "-1/2", "1/0", "1 /2", "+1/2", "2147483648/2", "01/2" })
        {
            Assert.ThrowsExactly<ArgumentException>(() => ElementFilter.Parse(invalid));
        }
    }
}
