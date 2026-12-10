namespace CoinMarketCapDataSources
{
    using System;

    using Skyline.DataMiner.Core.DataMinerSystem.Common;
    using Skyline.DataMiner.Core.GQI.Extensions;

    internal sealed class SourceQuery
    {
        private readonly object sync = new object();
        private readonly TableSchema schema;
        private readonly DmsTableReader reader;
        private readonly GQIStringArgument elementArgument = new GQIStringArgument("Element (agentId/elementId)") { IsRequired = false };
        private ElementFilter filter;
        private RowPager pager;
        private bool destroyed;

        internal SourceQuery(IGQIDMSInterface access, TableSchema schema)
        {
            if (access == null)
            {
                throw new ArgumentNullException(nameof(access));
            }

            this.schema = schema;
            reader = new DmsTableReader(() => access.GetConnection().GetDms());
        }

        internal SourceQuery(Func<IDms> getDms, TableSchema schema)
        {
            this.schema = schema;
            reader = new DmsTableReader(getDms);
        }

        internal GQIColumn[] GetColumns() => schema.GetColumns();

        internal GQIArgument[] GetArguments() => new GQIArgument[] { elementArgument };

        internal void SetArguments(OnArgumentsProcessedInputArgs args)
        {
            Configure(args.HasArgumentValue(elementArgument) ? args.GetArgumentValue(elementArgument) : null);
        }

        internal void Configure(string value)
        {
            var nextFilter = ElementFilter.Parse(value);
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
                if (pager == null)
                {
                    pager = new RowPager(reader.Read(schema, filter));
                }

                return pager.Next();
            }
        }

        internal void Destroy()
        {
            lock (sync)
            {
                ResetPager();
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
