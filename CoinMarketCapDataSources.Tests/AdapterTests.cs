namespace CoinMarketCapDataSources.Tests;

using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Skyline.DataMiner.Core.DataMinerSystem.Common;
using Skyline.DataMiner.Core.GQI.Extensions;

[TestClass]
public sealed class AdapterTests
{
    [TestMethod]
    public void AdapterReadsTypedTablesAndResolvesProductionWithoutNetworkDuringDiscovery()
    {
        var element = Element(1, 2, "Production");
        var table = new Mock<IDmsTable>(MockBehavior.Strict);
        table.Setup(t => t.GetRows()).Returns(new[] { Category("b"), Category("a") });
        element.Setup(e => e.GetTable(1100)).Returns(table.Object);
        var production = new Mock<IDmsProtocol>(MockBehavior.Strict);
        production.SetupGet(p => p.ReferencedVersion).Returns("1.0.0.1");
        var dms = new Mock<IDms>(MockBehavior.Strict);
        dms.Setup(d => d.GetElements()).Returns(new[] { element.Object });
        dms.Setup(d => d.GetProtocol("Exercise HTTP CoinMarketCap", "Production")).Returns(production.Object);
        var calls = 0;
        var reader = new DmsTableReader(() => { calls++; return dms.Object; });

        var rows = reader.Read(TableSchema.Categories, null);
        Assert.AreEqual(0, calls);
        var actual = rows.ToArray();
        Assert.AreEqual(1, calls);
        CollectionAssert.AreEqual(new[] { "a", "b" }, actual.Select(r => (string)r.Cells[3].Value).ToArray());
        table.Verify(t => t.GetRows(), Times.Once);
    }

    [TestMethod]
    public void MultipleElementsProduceUniqueKeysAndAreOrderedByNumericIdentity()
    {
        var first = Element(12, 3);
        var second = Element(1, 23);
        foreach (var element in new[] { first, second })
        {
            var table = new Mock<IDmsTable>();
            table.Setup(t => t.GetRows()).Returns(new[] { Category("same/id") });
            element.Setup(e => e.GetTable(1100)).Returns(table.Object);
        }

        var dms = new Mock<IDms>();
        dms.Setup(d => d.GetElements()).Returns(new[] { first.Object, second.Object });
        var rows = new DmsTableReader(() => dms.Object).Read(TableSchema.Categories, null).ToArray();
        Assert.AreEqual(2, rows.Select(r => r.Key).Distinct().Count());
        Assert.AreEqual(1, rows[0].Cells[0].Value);
    }

    [TestMethod]
    public void ExplicitFilterUsesGetElementAndRejectsWrongProtocolAndUnsupportedVersion()
    {
        var element = Element(1, 2, "1.0.0.2");
        var dms = new Mock<IDms>(MockBehavior.Strict);
        dms.Setup(d => d.GetElement(new DmsElementId(1, 2))).Returns(element.Object);
        var reader = new DmsTableReader(() => dms.Object);
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => reader.Read(TableSchema.Categories, ElementFilter.Parse("1/2")).ToArray());
        StringAssert.Contains(error.Message, "1.0.0.2");
        element.SetupGet(e => e.Protocol.Name).Returns("Other");
        Assert.ThrowsExactly<InvalidOperationException>(() => reader.Read(TableSchema.Categories, ElementFilter.Parse("1/2")).ToArray());
        dms.Verify(d => d.GetElements(), Times.Never);
    }

    [TestMethod]
    public void FailedElementIsNotSilentlyDroppedAndDuplicateKeysFail()
    {
        var element = Element(1, 2);
        var table = new Mock<IDmsTable>();
        table.Setup(t => t.GetRows()).Throws(new InvalidOperationException("sensitive underlying details"));
        element.Setup(e => e.GetTable(1100)).Returns(table.Object);
        var dms = new Mock<IDms>();
        dms.Setup(d => d.GetElements()).Returns(new[] { element.Object });
        var reader = new DmsTableReader(() => dms.Object);
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => reader.Read(TableSchema.Categories, null).ToArray());
        StringAssert.Contains(error.Message, "1/2");
        StringAssert.Contains(error.Message, "1100");
        Assert.DoesNotContain("sensitive", error.Message);
        table.Setup(t => t.GetRows()).Returns(new[] { Category("same"), Category("same") });
        Assert.ThrowsExactly<InvalidOperationException>(() => reader.Read(TableSchema.Categories, null).ToArray());
    }

    [TestMethod]
    public void SourceDiscoveryAndArgumentDefinitionDoNotRequestAConnection()
    {
        var access = new Mock<IGQIDMSInterface>(MockBehavior.Strict);
        var listings = new LatestListings(access.Object);
        var categories = new Categories(access.Object);
        Assert.HasCount(12, listings.GetColumns());
        Assert.HasCount(10, categories.GetColumns());
        Assert.HasCount(1, listings.GetInputArguments());
        Assert.HasCount(1, categories.GetInputArguments());
        listings.OnPrepareFetch(null);
        categories.OnPrepareFetch(null);
        listings.OnDestroy(null);
        categories.OnDestroy(null);
        access.Verify(a => a.GetConnection(), Times.Never);
    }

    [TestMethod]
    public void UnsupportedOrUnresolvedProductionFailsWithoutReadingTheTable()
    {
        var element = Element(1, 2, "Production");
        var production = new Mock<IDmsProtocol>(MockBehavior.Strict);
        production.SetupGet(p => p.ReferencedVersion).Returns("1.0.0.2");
        var dms = new Mock<IDms>(MockBehavior.Strict);
        dms.Setup(d => d.GetElements()).Returns(new[] { element.Object });
        dms.Setup(d => d.GetProtocol("Exercise HTTP CoinMarketCap", "Production")).Returns(production.Object);
        var reader = new DmsTableReader(() => dms.Object);
        var unsupported = Assert.ThrowsExactly<InvalidOperationException>(() => reader.Read(TableSchema.Categories, null).ToArray());
        StringAssert.Contains(unsupported.Message, "1.0.0.2");
        dms.Setup(d => d.GetProtocol("Exercise HTTP CoinMarketCap", "Production")).Throws(new InvalidOperationException("private"));
        var unresolved = Assert.ThrowsExactly<InvalidOperationException>(() => reader.Read(TableSchema.Categories, null).ToArray());
        StringAssert.Contains(unresolved.Message, "1/2");
        Assert.DoesNotContain("private", unresolved.Message);
        element.Verify(e => e.GetTable(It.IsAny<int>()), Times.Never);
    }

    [TestMethod]
    public void UnrelatedProtocolsAreExcludedButDiscoveryFailureIsReported()
    {
        var element = Element(1, 2);
        element.SetupGet(e => e.Protocol.Name).Returns("Other");
        var dms = new Mock<IDms>(MockBehavior.Strict);
        dms.Setup(d => d.GetElements()).Returns(new[] { element.Object });
        var reader = new DmsTableReader(() => dms.Object);
        Assert.IsEmpty(reader.Read(TableSchema.Categories, null));
        dms.Setup(d => d.GetElements()).Throws(new InvalidOperationException("private"));
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => reader.Read(TableSchema.Categories, null).ToArray());
        Assert.DoesNotContain("private", error.Message);
    }

    [TestMethod]
    public void MetadataFailureFailsTheQueryWithoutLeakingTransportDetails()
    {
        var element = Element(1, 2);
        element.SetupGet(e => e.Name).Throws(new InvalidOperationException("private transport details"));
        var dms = new Mock<IDms>(MockBehavior.Strict);
        dms.Setup(d => d.GetElements()).Returns(new[] { element.Object });
        var reader = new DmsTableReader(() => dms.Object);
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => reader.Read(TableSchema.Categories, null).ToArray());
        Assert.DoesNotContain("private", error.Message);
        Assert.IsNotNull(error.InnerException);
    }

    private static Mock<IDmsElement> Element(int agent, int id, string version = "1.0.0.1")
    {
        var element = new Mock<IDmsElement>(MockBehavior.Strict);
        element.SetupGet(e => e.AgentId).Returns(agent);
        element.SetupGet(e => e.Id).Returns(id);
        element.SetupGet(e => e.Name).Returns("Cache");
        element.SetupGet(e => e.Protocol.Name).Returns("Exercise HTTP CoinMarketCap");
        element.SetupGet(e => e.Protocol.Version).Returns(version);
        return element;
    }

    private static object[] Category(string id) => new object[] { id, "Name", "Title", 1d, null, 2d, 0d };
}
