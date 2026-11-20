using System;
using System.Collections.Generic;
using System.Linq;

namespace Aegis.Infrastructure.Services
{
    public static class AppVaultHelper
    {
        public static (string NextRotationDate, int DaysRemaining, string ExpiryStatus) ComputePasswordLifecycle(
            DateTimeOffset lastChangedAt,
            int rotationDays,
            DateTimeOffset? referenceNow = null)
        {
            var now = referenceNow ?? DateTimeOffset.UtcNow;
            int days = Math.Clamp(rotationDays <= 0 ? 90 : rotationDays, 7, 365);
            var next = lastChangedAt.AddDays(days);
            int remaining = (int)Math.Ceiling((next.Date - now.Date).TotalDays);

            string status = remaining < 0 ? "EXPIRED"
                : remaining <= 7 ? "EXPIRING_SOON"
                : "OK";

            return (next.ToString("yyyy-MM-dd"), remaining, status);
        }

        public static List<string> ParseRelatedCodes(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new List<string>();
            return raw.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim().ToUpperInvariant())
                .Distinct()
                .ToList();
        }

        public static List<ParsedLegalDocItem> MatchLegalDocsForApp(
            string appCode,
            string appName,
            string? governanceDocRef,
            IEnumerable<ParsedLegalDocItem> allLegalDocs)
        {
            string code = (appCode ?? string.Empty).Trim().ToUpperInvariant();
            string normCode = new string(code.Where(char.IsLetterOrDigit).ToArray());
            string normName = (appName ?? string.Empty).Trim().ToLowerInvariant();
            string docRef = (governanceDocRef ?? string.Empty).Trim().ToLowerInvariant();

            return allLegalDocs.Where(d =>
            {
                if (d.LinkedAppCodes != null && d.LinkedAppCodes.Any(c => string.Equals(c, code, StringComparison.OrdinalIgnoreCase)))
                    return true;

                string scope = (d.SystemScope ?? string.Empty).Trim();
                string normScope = new string(scope.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
                if (!string.IsNullOrEmpty(normCode) && !string.IsNullOrEmpty(normScope) &&
                    (normScope.Contains(normCode) || normCode.Contains(normScope)))
                    return true;

                if (!string.IsNullOrEmpty(normName) && scope.Contains(normName, StringComparison.OrdinalIgnoreCase))
                    return true;

                if (!string.IsNullOrEmpty(docRef) && !string.IsNullOrEmpty(d.DocNumber) &&
                    docRef.Contains(d.DocNumber, StringComparison.OrdinalIgnoreCase))
                    return true;

                return false;
            }).ToList();
        }
    }
}
