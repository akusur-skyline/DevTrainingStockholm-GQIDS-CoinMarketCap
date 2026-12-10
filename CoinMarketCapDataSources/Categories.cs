namespace CoinMarketCapDataSources
{
    using Skyline.DataMiner.Core.GQI.Extensions;

    /// <summary>Reads cryptocurrency categories cached by the CoinMarketCap training connector.</summary>
    [GQIMetaData(Name = "CoinMarketCap - Categories")]
    public sealed class Categories : IGQIDataSource, IGQIInputArguments, IGQIOnPrepareFetch, IGQIOnDestroy
    {
        private readonly SourceQuery query;

        /// <summary>Creates a source using the connection supplied by the GQI runtime.</summary>
        /// <param name="access">The query-user DMS access service.</param>
        public Categories(IGQIDMSInterface access)
        {
            query = new SourceQuery(access, TableSchema.Categories);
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
