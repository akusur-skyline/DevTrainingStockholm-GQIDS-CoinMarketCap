namespace CoinMarketCap.Shared
{
    using System;
    using System.Globalization;
    using System.Linq;
    using Skyline.DataMiner.Analytics.GenericInterface;

    internal sealed class TableSchema
    {
        internal static readonly TableSchema Listings = new TableSchema(
            1000,
            new[] { "Id", "Name", "Symbol", "Rank", "Price Usd", "MarketCap Usd", "Volume 24h Usd", "Change 24h Percent", "Last Updated" },
            new[] { false, false, false, true, true, true, true, true, false });

        internal static readonly TableSchema Categories = new TableSchema(
            1100,
            new[] { "Id", "Name", "Title", "Token Count", "MarketCap Usd", "Volume 24h Usd", "Change 24h Percent" },
            new[] { false, false, false, true, true, true, true });

        private readonly string[] names;
        private readonly bool[] numeric;

        private TableSchema(int tableId, string[] names, bool[] numeric)
        {
            TableId = tableId;
            this.names = names;
            this.numeric = numeric;
        }

        internal int TableId { get; }

        internal GQIColumn[] GetColumns() =>
            new GQIColumn[] { new GQIIntColumn("AgentId"), new GQIIntColumn("ElementId"), new GQIStringColumn("ElementName") }
                .Concat(names.Select((name, i) => numeric[i] ? (GQIColumn)new GQIDoubleColumn(name) : new GQIStringColumn(name)))
                .ToArray();

        internal GQIRow Map(ElementIdentity element, object[] values)
        {
            if (values == null || values.Length != names.Length || !(values[0] is string id) || String.IsNullOrWhiteSpace(id))
            {
                throw new InvalidOperationException("Cached table row has an invalid shape or missing string ID.");
            }

            var cells = new object[] { element.AgentId, element.ElementId, element.Name }
                .Concat(values.Select((value, i) => numeric[i] ? ReadNumber(value) : ReadString(value)))
                .Select(value => new GQICell { Value = value }).ToArray();
            var key = element.Key + "/" + TableId.ToString(CultureInfo.InvariantCulture) + "/" +
                id.Length.ToString(CultureInfo.InvariantCulture) + ":" + id;
            return new GQIRow(key, cells);
        }

        private static object ReadString(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return null;
            }

            return value is string ? value : throw new InvalidOperationException("Cached text column contains a non-string value.");
        }

        private static object ReadNumber(object value)
        {
            if (value == null || value == DBNull.Value || (value is string text && String.IsNullOrWhiteSpace(text)))
            {
                return null;
            }

            var code = Type.GetTypeCode(value.GetType());
            if (code != TypeCode.String && (code < TypeCode.SByte || code > TypeCode.Decimal))
            {
                throw new InvalidOperationException("Cached numeric column contains a non-numeric value.");
            }

            if (!Double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out double result)
                || Double.IsNaN(result) || Double.IsInfinity(result))
            {
                throw new InvalidOperationException("Cached numeric column contains an invalid or non-finite value.");
            }

            return result;
        }
    }
}
