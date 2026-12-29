namespace CoinMarketCap
{
    using System;
    using CoinMarketCap.Shared;
    using Skyline.DataMiner.Analytics.GenericInterface;
    using Skyline.DataMiner.Net.Messages;

    /// <summary>Reads latest listings cached by the CoinMarketCap training connector.</summary>
    [GQIMetaData(Name = "CoinMarketCap - Cached latest listings")]
    public sealed class LatestListingsSource : IGQIDataSource, IGQIOnInit, IGQIInputArguments, IGQIOnPrepareFetch, IGQIOnDestroy
    {
        private readonly SourceQuery query = new SourceQuery(TableSchema.Listings);

        /// <summary>Creates a source for the GQI lifecycle.</summary>
        public LatestListingsSource()
        {
        }

        internal LatestListingsSource(Func<DMSMessage[], DMSMessage[]> send)
        {
            query.Initialize(send, null);
        }

        /// <inheritdoc />
        public OnInitOutputArgs OnInit(OnInitInputArgs args)
        {
            query.Initialize(args.DMS.SendMessages, args.Logger);
            return default;
        }

        /// <inheritdoc />
        public GQIColumn[] GetColumns() => query.GetColumns();

        /// <inheritdoc />
        public GQIArgument[] GetInputArguments() => query.GetArguments();

        /// <inheritdoc />
        public OnArgumentsProcessedOutputArgs OnArgumentsProcessed(OnArgumentsProcessedInputArgs args)
        {
            query.SetArguments(args);
            return default;
        }

        /// <inheritdoc />
        public OnPrepareFetchOutputArgs OnPrepareFetch(OnPrepareFetchInputArgs args)
        {
            query.Prepare();
            return default;
        }

        /// <inheritdoc />
        public GQIPage GetNextPage(GetNextPageInputArgs args) => query.Next();

        /// <inheritdoc />
        public OnDestroyOutputArgs OnDestroy(OnDestroyInputArgs args)
        {
            query.Destroy();
            return default;
        }
    }
}
