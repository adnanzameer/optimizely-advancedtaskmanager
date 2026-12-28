using System;
using System.Collections.Generic;
using System.Linq;

namespace AdvancedTaskManager.Features.AdvancedTask
{
    /// <summary>
    /// Normalises user supplied filter values from the query string to a known, safe set of values.
    /// </summary>
    public static class TaskFilters
    {
        public const string StatusInReview = "inreview";
        public const string StatusApproved = "approved";
        public const int MaxTextLength = 200;

        /// <summary>Returns "approved" or "inreview". Anything else (including empty) is treated as "inreview".</summary>
        public static string NormalizeStatus(string? status)
        {
            return string.Equals(status?.Trim(), StatusApproved, StringComparison.OrdinalIgnoreCase)
                ? StatusApproved
                : StatusInReview;
        }

        /// <summary>Returns "page", "block", "asset" or an empty string (all types).</summary>
        public static string NormalizeContentType(string? contentType)
        {
            var value = contentType?.Trim().ToLowerInvariant();
            return value is "page" or "block" or "asset" ? value : string.Empty;
        }

        /// <summary>
        /// Parses a comma separated list of ids. Invalid, zero and negative values are dropped, duplicates removed.
        /// </summary>
        public static List<int> ParseIds(string? values, int maxCount)
        {
            if (string.IsNullOrWhiteSpace(values))
                return new List<int>();

            return values
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(v => int.TryParse(v, out var id) ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .Take(maxCount)
                .ToList();
        }

        /// <summary>Trims the value and limits it to <see cref="MaxTextLength"/> characters.</summary>
        public static string NormalizeText(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var trimmed = value.Trim();
            return trimmed.Length > MaxTextLength ? trimmed.Substring(0, MaxTextLength) : trimmed;
        }
    }
}