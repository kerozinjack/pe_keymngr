using System.Globalization;

namespace PeKeyMngr.Data
{
    public static class FloorOrdering
    {
        public static IComparer<string> Ascending { get; } =
            Comparer<string>.Create((left, right) => Compare(left, right, false));

        public static IComparer<string> Descending { get; } =
            Comparer<string>.Create((left, right) => Compare(left, right, true));

        private static int? GetFloorNumber(string? floor)
        {
            string normalized = (floor ?? string.Empty).Trim();

            // fsz=0
            if (normalized.Equals("FSZ", StringComparison.OrdinalIgnoreCase) ||
                normalized.Equals("Földszint", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            // seeder miatt
            if (normalized.StartsWith("Floor ", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized[6..].Trim();
            }

            if (normalized.EndsWith(" emelet", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized[..^7].Trim();
            }

            normalized = normalized.TrimEnd('.').Trim();

            if (int.TryParse(normalized, NumberStyles.Integer,
                CultureInfo.InvariantCulture, out int floorNumber))
            {
                return floorNumber;
            }

            return normalized.ToUpperInvariant() switch
            {
                "I" => 1,
                "II" => 2,
                "III" => 3,
                "IV" => 4,
                "V" => 5,
                "VI" => 6,
                "VII" => 7,
                "VIII" => 8,
                "IX" => 9,
                "X" => 10,
                _ => null
            };
        }

        private static int Compare(string? left, string? right, bool descending)
        {
            int? leftNumber = GetFloorNumber(left);
            int? rightNumber = GetFloorNumber(right);

            if (leftNumber is int leftValue && rightNumber is int rightValue)
            {
                int result = descending
                    ? rightValue.CompareTo(leftValue)
                    : leftValue.CompareTo(rightValue);
                if (result != 0)
                {
                    return result;
                }
            }
            else if (leftNumber.HasValue != rightNumber.HasValue)
            {
                return leftNumber.HasValue ? -1 : 1;
            }

            int nameComparison = StringComparer.OrdinalIgnoreCase.Compare(left, right);
            return nameComparison != 0 ? nameComparison : StringComparer.Ordinal.Compare(left, right);
        }
    }
}