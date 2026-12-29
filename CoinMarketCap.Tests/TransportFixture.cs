namespace CoinMarketCap.Tests;

using Skyline.DataMiner.Net.Messages;

internal sealed class TransportFixture
{
    internal Dictionary<int, object[][]> Rows { get; } = new Dictionary<int, object[][]>();

    internal List<int> ReadTables { get; } = new List<int>();

    internal LiteElementInfoEvent[] Elements { get; set; } = new[] { Element(1, 2) };

    internal string ProductionVersion { get; set; } = "1.0.0.1";

    internal int Calls { get; private set; }

    internal GetLiteElementInfo LastSelection { get; private set; }

    internal static LiteElementInfoEvent Element(int agent, int element, string version = "1.0.0.1") =>
        new LiteElementInfoEvent
        {
            DataMinerID = agent,
            ElementID = element,
            Name = "Cache",
            Protocol = "Exercise HTTP CoinMarketCap",
            ProtocolVersion = version,
        };

    internal DMSMessage[] Send(DMSMessage[] requests)
    {
        Calls++;
        var request = requests.Single();
        if (request is GetLiteElementInfo selection)
        {
            LastSelection = selection;
            return Elements.Where(e => selection.ElementID == Int32.MaxValue ||
                (e.DataMinerID == selection.DataMinerID && e.ElementID == selection.ElementID)).Cast<DMSMessage>().ToArray();
        }

        if (request is GetInfoMessage)
        {
            return new DMSMessage[]
            {
                new GetProtocolsResponseMessage
                {
                    Protocol = "Exercise HTTP CoinMarketCap",
                    VersionDetails = new[] { new ProtocolVersionDetails { Version = "Production", ReferencedProtocol = ProductionVersion } },
                },
            };
        }

        if (request is GetPartialTableMessage table)
        {
            CollectionAssert.AreEqual(new[] { "forceFullTable=true" }, table.Filters);
            ReadTables.Add(table.ParameterID);
            var rows = Rows[table.ParameterID];
            var columns = rows.Length == 0 ? Array.Empty<ParameterValue>() :
                Enumerable.Range(0, rows[0].Length).Select(c => ArrayValue(
                    rows.Select(row => ArrayValue(new[] { Value(row[c]) })).ToArray())).ToArray();
            return new DMSMessage[] { new ParameterChangeEventMessage { NewValue = ArrayValue(columns) } };
        }

        throw new InvalidOperationException("Unexpected request type: " + request.GetType().Name);
    }

    internal static ParameterValue ArrayValue(ParameterValue[] values) =>
        new ParameterValue { ValueType = ParameterValueType.Array, ArrayValue = values };

    private static ParameterValue Value(object value) =>
        value == null ? new ParameterValue() :
        value is string text ? new ParameterValue(text) :
        new ParameterValue(Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture));
}
