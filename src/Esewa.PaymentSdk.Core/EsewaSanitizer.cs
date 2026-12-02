using System.Text.RegularExpressions;

namespace Esewa.PaymentSdk.Core;

/// <summary>
/// Utility to redact sensitive credentials, tokens, and secrets from logs and diagnostic traces.
/// </summary>
public static class EsewaSanitizer
{
    private static readonly Regex JsonSensitiveKeysRegex = new(
        @"(""(?:secret[_-]?key|password|token[_-]?merchant[_-]?password|pin|otp|token)"")\s*:\s*""([^""]+)""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex QueryParamSensitiveRegex = new(
        @"(secret[_-]?key|password|token|otp|pin)=([^&]+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Masks sensitive JSON key values with [REDACTED].
    /// </summary>
    public static string SanitizeJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return string.Empty;
        }

        return JsonSensitiveKeysRegex.Replace(json, "$1:\"[REDACTED]\"");
    }

    /// <summary>
    /// Masks sensitive query string values with [REDACTED].
    /// </summary>
    public static string SanitizeUri(Uri? uri)
    {
        if (uri == null)
        {
            return string.Empty;
        }

        var uriString = uri.ToString();
        return QueryParamSensitiveRegex.Replace(uriString, "$1=[REDACTED]");
    }
}
