namespace CoinMarketCapDataSources.Tests;

using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Skyline.DataMiner.Core.GQI.Extensions;

[TestClass]
public sealed class PagingTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(500)]
    [DataRow(501)]
    [DataRow(1000)]
    public void PagingIsFiniteAndPreservesAllRowsExactlyOnce(int count)
    {
        using var pager = new RowPager(Enumerable.Range(0, count).Select(i => new GQIRow(i.ToString(), Array.Empty<GQICell>())));
        var keys = new List<string>();
        GQIPage page;
        do
        {
            page = pager.Next();
            Assert.IsLessThanOrEqualTo(500, page.Rows.Length);
            keys.AddRange(page.Rows.Select(r => r.Key));
            Assert.IsLessThanOrEqualTo(count, keys.Count);
        }
        while (page.HasNextPage);

        Assert.HasCount(count, keys);
        Assert.AreEqual(count, keys.Distinct().Count());
        Assert.IsEmpty(pager.Next().Rows);
    }

    [TestMethod]
    public void RetrievalIsLazyAndReadsOnlyOneLookaheadRow()
    {
        var read = 0;
        IEnumerable<GQIRow> Rows()
        {
            for (var i = 0; i < 2000; i++)
            {
                read++;
                yield return new GQIRow(i.ToString(), Array.Empty<GQICell>());
            }
        }

        using var pager = new RowPager(Rows());
        Assert.AreEqual(0, read);
        Assert.IsTrue(pager.Next().HasNextPage);
        Assert.AreEqual(501, read);
    }

    [TestMethod]
    public void FailureMakesTheQueryTerminalInsteadOfReturningPartialSuccess()
    {
        IEnumerable<GQIRow> Rows()
        {
            yield return new GQIRow("first", Array.Empty<GQICell>());
            throw new InvalidOperationException("offline failure");
        }

        using var pager = new RowPager(Rows());
        Assert.ThrowsExactly<InvalidOperationException>(() => pager.Next());
        Assert.ThrowsExactly<InvalidOperationException>(() => pager.Next());
    }
}
