namespace CoinMarketCap.Shared
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Skyline.DataMiner.Analytics.GenericInterface;
    using Skyline.DataMiner.Net.Messages;

    internal sealed class DmsTableReader
    {
        internal const string ProtocolName = "Exercise HTTP CoinMarketCap";
        internal const string SupportedVersion = "1.0.0.1";
        private readonly Func<DMSMessage[], DMSMessage[]> send;

        internal DmsTableReader(Func<DMSMessage[], DMSMessage[]> send)
        {
            this.send = send ?? throw new ArgumentNullException(nameof(send));
        }

        internal IEnumerable<GQIRow> Read(TableSchema schema, ElementIdentity filter)
        {
            foreach (var element in SelectElements(filter))
            {
                var identity = new ElementIdentity(element.DataMinerID, element.ElementID, element.Name);
                var rows = ReadTable(identity, schema.TableId);
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var values in rows.OrderBy(row => row?.FirstOrDefault() as string, StringComparer.Ordinal))
                {
                    var row = schema.Map(identity, values);
                    if (!keys.Add(row.Key))
                    {
                        throw new InvalidOperationException("Duplicate cached row ID in element " + identity.Key + ".");
                    }

                    yield return row;
                }
            }
        }

        private LiteElementInfoEvent[] SelectElements(ElementIdentity filter)
        {
            var request = new GetLiteElementInfo
            {
                ProtocolName = ProtocolName,
                IncludeStopped = true,
                IncludePaused = true,
            };
            if (filter != null)
            {
                request.DataMinerID = filter.AgentId;
                request.ElementID = filter.ElementId;
            }

            var responses = Send(request);
            if (responses.Any(response => !(response is LiteElementInfoEvent)))
            {
                throw new InvalidOperationException("Unexpected response while discovering CoinMarketCap elements.");
            }

            var elements = responses.Cast<LiteElementInfoEvent>()
                .Where(e => String.Equals(e.Protocol, ProtocolName, StringComparison.Ordinal))
                .Where(e => filter == null || (e.DataMinerID == filter.AgentId && e.ElementID == filter.ElementId))
                .OrderBy(e => e.DataMinerID).ThenBy(e => e.ElementID).ToArray();
            if (filter != null && elements.Length != 1)
            {
                throw new InvalidOperationException("The requested CoinMarketCap element is missing, inaccessible, or uses another protocol.");
            }

            return elements;
        }

        private object[][] ReadTable(ElementIdentity element, int tableId)
        {
            var request = new GetPartialTableMessage
            {
                DataMinerID = element.AgentId,
                ElementID = element.ElementId,
                ParameterID = tableId,
                Filters = new[] { "forceFullTable=true" },
            };
            var responses = Send(request);
            if (responses.Length != 1 || !(responses[0] is ParameterChangeEventMessage table))
            {
                throw new InvalidOperationException("Cannot read cached table " + tableId + " from element " + element.Key + ".");
            }

            return TableResponse.Read(table.NewValue);
        }

        private DMSMessage[] Send(DMSMessage request) =>
            send(new[] { request }) ?? throw new InvalidOperationException("DataMiner did not return a response.");
    }
}
