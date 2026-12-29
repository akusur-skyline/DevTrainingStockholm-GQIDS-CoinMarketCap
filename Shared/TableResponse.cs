namespace CoinMarketCap.Shared
{
    using System;
    using System.Linq;
    using Skyline.DataMiner.Net.Messages;

    internal static class TableResponse
    {
        internal static object[][] Read(ParameterValue value)
        {
            if (value == null || !value.IsArray)
            {
                throw new InvalidOperationException("The cached table response is missing or is not an array.");
            }

            var columns = value.ArrayValue;
            if (columns.Length == 0)
            {
                return Array.Empty<object[]>();
            }

            if (columns.Any(column => column == null || !column.IsArray))
            {
                throw new InvalidOperationException("The cached table response contains an invalid column.");
            }

            var rowCount = columns[0].ArrayValue.Length;
            if (columns.Any(column => column.ArrayValue.Length != rowCount))
            {
                throw new InvalidOperationException("The cached table response has unequal column lengths.");
            }

            return Enumerable.Range(0, rowCount)
                .Select(row => columns.Select(column => ReadCell(column.ArrayValue[row])).ToArray()).ToArray();
        }

        private static object ReadCell(ParameterValue cell)
        {
            if (cell == null || cell.IsEmpty)
            {
                return null;
            }

            if (!cell.IsArray || cell.ArrayValue.Length == 0)
            {
                throw new InvalidOperationException("The cached table response contains an invalid cell.");
            }

            var value = cell.ArrayValue[0];
            return value == null || value.IsEmpty ? null : value.InteropValue;
        }
    }
}
