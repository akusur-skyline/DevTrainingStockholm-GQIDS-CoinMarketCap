namespace CoinMarketCapDataSources.Tests;

using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Skyline.DataMiner.Core.DataMinerSystem.Common;
using Skyline.DataMiner.Core.GQI.Extensions;

[TestClass]
public sealed class LifecycleTests
{
    [TestMethod]
    public void PrepareReplaysFreshDataAndDestroyPreventsFurtherReads()
    {
        var dms = new Mock<IDms>(MockBehavior.Strict);
        dms.Setup(d => d.GetElements()).Returns(Array.Empty<IDmsElement>());
        var calls = 0;
        var query = new SourceQuery(() => { calls++; return dms.Object; }, TableSchema.Categories);
        query.Configure(null);
        query.Prepare();
        Assert.AreEqual(0, calls);
        Assert.IsEmpty(query.Next().Rows);
        Assert.IsEmpty(query.Next().Rows);
        Assert.AreEqual(1, calls);
        query.Prepare();
        Assert.IsEmpty(query.Next().Rows);
        Assert.AreEqual(2, calls);
        query.Destroy();
        query.Destroy();
        Assert.ThrowsExactly<ObjectDisposedException>(() => query.Next());
        Assert.ThrowsExactly<ObjectDisposedException>(() => query.Prepare());
        Assert.ThrowsExactly<ObjectDisposedException>(() => query.Configure(null));
    }

    [TestMethod]
    public void FilterIsValidatedBeforeConnectingAndTargetedQueriesDoNotEnumerateDms()
    {
        var element = new Mock<IDmsElement>(MockBehavior.Strict);
        element.SetupGet(e => e.AgentId).Returns(1);
        element.SetupGet(e => e.Id).Returns(2);
        element.SetupGet(e => e.Name).Returns("Cache");
        element.SetupGet(e => e.Protocol.Name).Returns("Exercise HTTP CoinMarketCap");
        element.SetupGet(e => e.Protocol.Version).Returns("1.0.0.1");
        var table = new Mock<IDmsTable>(MockBehavior.Strict);
        table.Setup(t => t.GetRows()).Returns(Array.Empty<object[]>());
        element.Setup(e => e.GetTable(1000)).Returns(table.Object);
        var dms = new Mock<IDms>(MockBehavior.Strict);
        dms.Setup(d => d.GetElement(new DmsElementId(1, 2))).Returns(element.Object);
        var calls = 0;
        var query = new SourceQuery(() => { calls++; return dms.Object; }, TableSchema.Listings);
        Assert.ThrowsExactly<ArgumentException>(() => query.Configure("bad"));
        Assert.AreEqual(0, calls);
        query.Configure("1/2");
        Assert.IsEmpty(query.Next().Rows);
        dms.Verify(d => d.GetElements(), Times.Never);
        query.Destroy();
    }

    [TestMethod]
    public void BothPublicSourcesSurfaceConnectionFailureAndAllowExplicitRefresh()
    {
        var access = new Mock<IGQIDMSInterface>(MockBehavior.Strict);
        access.Setup(a => a.GetConnection()).Throws(new InvalidOperationException("private transport details"));
        var listings = new LatestListings(access.Object);
        var categories = new Categories(access.Object);
        foreach (var source in new IGQIDataSource[] { listings, categories })
        {
            var error = Assert.ThrowsExactly<InvalidOperationException>(() => source.GetNextPage(null));
            Assert.DoesNotContain("private", error.Message);
            Assert.ThrowsExactly<InvalidOperationException>(() => source.GetNextPage(null));
            ((IGQIOnPrepareFetch)source).OnPrepareFetch(null);
            Assert.ThrowsExactly<InvalidOperationException>(() => source.GetNextPage(null));
            ((IGQIOnDestroy)source).OnDestroy(null);
        }

        access.Verify(a => a.GetConnection(), Times.Exactly(4));
    }
}
