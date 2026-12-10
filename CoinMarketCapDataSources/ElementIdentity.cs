namespace CoinMarketCapDataSources
{
    using System;
    using System.Globalization;

    internal sealed class ElementIdentity
    {
        internal ElementIdentity(int agentId, int elementId, string name)
        {
            AgentId = agentId;
            ElementId = elementId;
            Name = name;
        }

        internal int AgentId { get; }

        internal int ElementId { get; }

        internal string Name { get; }

        internal string Key => AgentId.ToString(CultureInfo.InvariantCulture) + "/" + ElementId.ToString(CultureInfo.InvariantCulture);
    }

    internal sealed class ElementFilter
    {
        private ElementFilter(int agentId, int elementId)
        {
            AgentId = agentId;
            ElementId = elementId;
        }

        internal int AgentId { get; }

        internal int ElementId { get; }

        internal static ElementFilter Parse(string value)
        {
            if (String.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var parts = value.Trim().Split('/');
            if (parts.Length != 2 || !TryId(parts[0], out int agent) || !TryId(parts[1], out int element))
            {
                throw new ArgumentException("Element must be empty or a positive agentId/elementId pair (for example 123/456).", nameof(value));
            }

            return new ElementFilter(agent, element);
        }

        private static bool TryId(string value, out int id)
        {
            return Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id)
                && id > 0
                && id.ToString(CultureInfo.InvariantCulture) == value;
        }
    }
}
