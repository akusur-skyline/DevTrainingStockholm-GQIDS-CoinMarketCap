namespace CoinMarketCap.Shared
{
    using System;
    using Skyline.DataMiner.Analytics.GenericInterface;
    using Skyline.DataMiner.Net.Messages;

    internal sealed class SourceQuery
    {
        private readonly object sync = new object();
        private readonly TableSchema schema;
        private readonly GQIStringArgument argument = new GQIStringArgument("Element (agentId/elementId)") { IsRequired = false };
        private DmsTableReader reader;
        private IGQILogger logger;
        private ElementIdentity filter;
        private RowPager pager;
        private bool destroyed;

        internal SourceQuery(TableSchema schema)
        {
            this.schema = schema;
        }

        internal void Initialize(Func<DMSMessage[], DMSMessage[]> send, IGQILogger log)
        {
            lock (sync)
            {
                EnsureAlive();
                reader = new DmsTableReader(send);
                logger = log;
                ResetPager();
            }
        }

        internal GQIColumn[] GetColumns() => schema.GetColumns();

        internal GQIArgument[] GetArguments() => new GQIArgument[] { argument };

        internal void SetArguments(OnArgumentsProcessedInputArgs args) =>
            Configure(args.HasArgumentValue(argument) ? args.GetArgumentValue(argument) : null);

        internal void Configure(string value)
        {
            var nextFilter = ElementIdentity.Parse(value);
            lock (sync)
            {
                EnsureAlive();
                ResetPager();
                filter = nextFilter;
            }
        }

        internal void Prepare()
        {
            lock (sync)
            {
                EnsureAlive();
                ResetPager();
            }
        }

        internal GQIPage Next()
        {
            lock (sync)
            {
                EnsureAlive();
                if (reader == null)
                {
                    throw new InvalidOperationException("GQI must initialize the data source before fetching rows.");
                }

                try
                {
                    if (pager == null)
                    {
                        pager = new RowPager(reader.Read(schema, filter));
                    }

                    return pager.Next();
                }
                catch (Exception ex)
                {
                    logger?.Error(ex, "Unable to retrieve cached CoinMarketCap table " + schema.TableId + ".");
                    throw new InvalidOperationException("Cannot read the cached CoinMarketCap data. Check element permissions, connector version, table data, and GQI logs.", ex);
                }
            }
        }

        internal void Destroy()
        {
            lock (sync)
            {
                ResetPager();
                reader = null;
                logger = null;
                destroyed = true;
            }
        }

        private void EnsureAlive()
        {
            if (destroyed)
            {
                throw new ObjectDisposedException(nameof(SourceQuery));
            }
        }

        private void ResetPager()
        {
            pager?.Dispose();
            pager = null;
        }
    }
}
