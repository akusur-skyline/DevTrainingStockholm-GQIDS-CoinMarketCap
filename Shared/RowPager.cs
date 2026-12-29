namespace CoinMarketCap.Shared
{
    using System;
    using System.Collections.Generic;
    using Skyline.DataMiner.Analytics.GenericInterface;

    internal sealed class RowPager : IDisposable
    {
        private const int PageSize = 500;
        private readonly IEnumerator<GQIRow> enumerator;
        private GQIRow pending;
        private bool complete;
        private bool failed;

        internal RowPager(IEnumerable<GQIRow> rows)
        {
            enumerator = rows.GetEnumerator();
        }

        internal GQIPage Next()
        {
            if (failed)
            {
                throw new InvalidOperationException("The cached-data query failed. Refresh to start a new query.");
            }

            if (complete)
            {
                return new GQIPage(Array.Empty<GQIRow>()) { HasNextPage = false };
            }

            try
            {
                return ReadPage();
            }
            catch
            {
                failed = true;
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            if (!complete)
            {
                enumerator.Dispose();
                complete = true;
                pending = null;
            }
        }

        private GQIPage ReadPage()
        {
            var rows = new List<GQIRow>(PageSize);
            if (pending != null)
            {
                rows.Add(pending);
                pending = null;
            }

            while (rows.Count < PageSize && enumerator.MoveNext())
            {
                rows.Add(enumerator.Current);
            }

            if (rows.Count == PageSize && enumerator.MoveNext())
            {
                pending = enumerator.Current;
            }
            else
            {
                Dispose();
            }

            return new GQIPage(rows.ToArray()) { HasNextPage = !complete };
        }
    }
}
