namespace CoinMarketCapDataSources
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Skyline.DataMiner.Core.DataMinerSystem.Common;
    using Skyline.DataMiner.Core.GQI.Extensions;

    internal sealed class DmsTableReader
    {
        internal const string ProtocolName = "Exercise HTTP CoinMarketCap";
        internal const string SupportedVersion = "1.0.0.1";

        private readonly Func<IDms> getDms;

        internal DmsTableReader(Func<IDms> getDms)
        {
            this.getDms = getDms ?? throw new ArgumentNullException(nameof(getDms));
        }

        internal IEnumerable<GQIRow> Read(TableSchema schema, ElementFilter filter)
        {
            var dms = Connect();
            foreach (var element in SelectElements(dms, filter))
            {
                var identity = ReadIdentity(element);
                ValidateVersion(dms, element, identity);
                var rows = ReadTable(element, schema.TableId, identity);
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var values in rows.OrderBy(row => row?.FirstOrDefault() as string, StringComparer.Ordinal))
                {
                    var row = Map(schema, identity, values);
                    if (!keys.Add(row.Key))
                    {
                        throw new InvalidOperationException("Duplicate cached row ID in element " + identity.Key + ", table " + schema.TableId + ".");
                    }

                    yield return row;
                }
            }
        }

        private static ElementIdentity ReadIdentity(IDmsElement element)
        {
            try
            {
                return new ElementIdentity(element.AgentId, element.Id, element.Name);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Cannot read metadata for a selected CoinMarketCap element. Check availability and permissions.", ex);
            }
        }

        private static IDmsElement[] SelectElements(IDms dms, ElementFilter filter)
        {
            try
            {
                if (filter != null)
                {
                    var element = dms.GetElement(new DmsElementId(filter.AgentId, filter.ElementId));
                    if (!String.Equals(element.Protocol.Name, ProtocolName, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException("The selected element does not run the supported protocol.");
                    }

                    return new[] { element };
                }

                return dms.GetElements()
                    .Where(element => String.Equals(element.Protocol.Name, ProtocolName, StringComparison.Ordinal))
                    .OrderBy(element => element.AgentId).ThenBy(element => element.Id).ToArray();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Unable to discover the requested CoinMarketCap elements. Check the filter, element availability, and query-user permissions.", ex);
            }
        }

        private static void ValidateVersion(IDms dms, IDmsElement element, ElementIdentity identity)
        {
            string version;
            try
            {
                version = element.Protocol.Version;
                if (String.Equals(version, "Production", StringComparison.OrdinalIgnoreCase))
                {
                    version = dms.GetProtocol(ProtocolName, "Production").ReferencedVersion;
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Cannot resolve protocol version for element " + identity.Key + ".", ex);
            }

            if (!String.Equals(version, SupportedVersion, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Unsupported protocol version '" + version + "' for element " + identity.Key + "; required " + SupportedVersion + ".");
            }
        }

        private static object[][] ReadTable(IDmsElement element, int tableId, ElementIdentity identity)
        {
            try
            {
                return element.GetTable(tableId).GetRows() ?? throw new InvalidOperationException("Missing table response.");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Cannot read cached table " + tableId + " from element " + identity.Key + ". Check element state and permissions.", ex);
            }
        }

        private static GQIRow Map(TableSchema schema, ElementIdentity identity, object[] values)
        {
            try
            {
                return schema.Map(identity, values);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Invalid cached row in element " + identity.Key + ", table " + schema.TableId + ".", ex);
            }
        }

        private IDms Connect()
        {
            try
            {
                return getDms() ?? throw new InvalidOperationException("Missing DMS connection.");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Cannot access DataMiner using the GQI query-user connection.", ex);
            }
        }
    }
}
