namespace CoinMarketCap.Shared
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

        internal static ElementIdentity Parse(string value)
        {
            if (String.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var parts = value.Trim().Split('/');
            if (parts.Length != 2 || !TryId(parts[0], out int agent) || !TryId(parts[1], out int element))
            {
                throw new ArgumentException("Element must be empty or a positive agentId/elementId pair, for example 123/456.", nameof(value));
            }

            return new ElementIdentity(agent, element, null);
        }

        private static bool TryId(string value, out int id) =>
            Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id) &&
            id > 0 && id.ToString(CultureInfo.InvariantCulture) == value;
    }
}
