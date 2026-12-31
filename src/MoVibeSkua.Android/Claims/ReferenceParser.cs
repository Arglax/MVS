using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
namespace MoVibeSkua.Android.Claims;
public readonly record struct ParsedPayment(string? Reference, decimal? Amount);
public static class ReferenceParser
{
private static readonly Regex Labeled = new(
@"(?:instapay\s*ref(?:erence)?(?:\s*(?:no|number|#))?|ref(?:erence)?\s*(?:no|number|id|code|#)|reference|transaction\s*(?:id|no|number|ref(?:erence)?)|trace\s*(?:no|number)|txn\s*(?:id|no))\.?\s*[:#.\-]?\s*\n?\s*([A-Z0-9][A-Z0-9 \-]{4,40}[A-Z0-9])",
RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
private static readonly Regex DigitRun = new(@"\d[\d ]{6,}\d", RegexOptions.CultureInvariant);
private static readonly Regex SignedAmount = new(
@"(?:₱|PHP|Php|(?<![A-Za-z])P(?=\s?\d)|\$|USD)\s?(\d{1,3}(?:,\d{3})+(?:\.\d{1,2})?|\d+(?:\.\d{1,2})?)",
RegexOptions.CultureInvariant);
private static readonly Regex LabeledAmount = new(
@"(?:total\s*amount|amount\s*(?:sent|paid|transferred)?|total|you\s*sent|you\s*paid)\s*[:\-]?\s*\n?\s*(?:₱|PHP|Php|P|\$|USD)?\s?(\d{1,3}(?:,\d{3})+(?:\.\d{1,2})?|\d+(?:\.\d{1,2})?)",
RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
public static ParsedPayment Parse(string? text)
{
if (string.IsNullOrWhiteSpace(text))
return new ParsedPayment(null, null);
return new ParsedPayment(FindReference(text), FindAmount(text));
}
public static string? FindReference(string text)
{
foreach (Match match in Labeled.Matches(text))
{
string candidate = Clean(match.Groups[1].Value);
if (candidate.Length is >= 6 and <= 30 && HasDigit(candidate))
return candidate;
}
string? longest = null;
foreach (Match match in DigitRun.Matches(text))
{
string digits = match.Value.Replace(" ", string.Empty);
if (digits.Length < 8 || digits.Length > 30 || LooksLikePhoneOrDate(digits))
continue;
if (longest is null || digits.Length > longest.Length)
longest = digits;
}
return longest;
}
public static decimal? FindAmount(string text)
{
List<decimal> found = new();
foreach (Match match in LabeledAmount.Matches(text))
if (TryAmount(match.Groups[1].Value, out decimal value))
return value;
foreach (Match match in SignedAmount.Matches(text))
if (TryAmount(match.Groups[1].Value, out decimal value))
found.Add(value);
if (found.Count == 0)
return null;
decimal first = found[0];
return found.TrueForAll(v => v == first) ? first : null;
}
private static bool TryAmount(string raw, out decimal value) =>
decimal.TryParse(raw.Replace(",", string.Empty), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
&& value > 0 && value <= 1_000_000;
private static string Clean(string raw)
{
string trimmed = raw.Trim();
int cut = trimmed.IndexOf("  ", StringComparison.Ordinal);
if (cut > 0)
trimmed = trimmed[..cut];
string[] parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
List<string> kept = new();
foreach (string part in parts)
{
if (kept.Count > 0 && !HasDigit(part))
break;
kept.Add(part);
}
return string.Concat(kept).Replace("-", string.Empty);
}
private static bool HasDigit(string value)
{
foreach (char c in value)
if (char.IsAsciiDigit(c))
return true;
return false;
}
private static bool LooksLikePhoneOrDate(string digits) =>
(digits.Length == 11 && digits.StartsWith("09", StringComparison.Ordinal))
|| (digits.Length == 12 && digits.StartsWith("639", StringComparison.Ordinal))
|| (digits.Length == 8 && (digits.StartsWith("20", StringComparison.Ordinal) || digits.StartsWith("19", StringComparison.Ordinal)));
}
