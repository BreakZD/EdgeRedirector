using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace EdgeRedirector.Shared
{
    public static class UrlExtractor
    {
        public const int MaxUrlLength = 32000;
        private const int MaxDecodePasses = 2;

        private static readonly string[] EdgePrefixes = new string[]
        {
            "microsoft-edge-holographic:",
            "microsoft-edge:"
        };

        private static readonly string[] IgnoredEdgeFlags = new string[]
        {
            "--type=",
            "--crashpad-handler",
            "--no-startup-window",
            "--win-session-start",
            "--headless",
            "--uninstall",
            "--update",
            "--remote-debugging-port",
            "--windows-store-app",
            "--utility-sub-type=",
            "--gpu-process",
            "--app-id=",
            "--app=",
            "--from-installer"
        };

        // Supports standard ASCII TLDs and Punycode IDN TLDs (e.g. xn--3e0b707e).
        private static readonly Regex BareHostRegex = new Regex(
            @"^(?:localhost|(?:\d{1,3}\.){3}\d{1,3}|\[[0-9a-fA-F:]+\]|(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?\.)+(?:[a-zA-Z]{2,}|xn--[a-zA-Z0-9-]{2,}))(?::\d{1,5})?(?:[/?#].*)?$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static bool ShouldPassThroughIfeo(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                return true;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.IsNullOrEmpty(a))
                {
                    continue;
                }

                string lower = a.Trim().ToLowerInvariant();
                for (int j = 0; j < IgnoredEdgeFlags.Length; j++)
                {
                    if (lower.StartsWith(IgnoredEdgeFlags[j], StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static string ExtractFromArgs(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                return null;
            }

            bool afterSingleArg = false;
            for (int i = 0; i < args.Length; i++)
            {
                string raw = args[i];
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                string trimmed = raw.Trim();
                if (!afterSingleArg)
                {
                    if (string.Equals(trimmed, "--protocol", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(trimmed, "--ifeo", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(trimmed, "--edge-redirect", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (string.Equals(trimmed, "--single-argument", StringComparison.OrdinalIgnoreCase))
                    {
                        afterSingleArg = true;
                        continue;
                    }
                }

                if (afterSingleArg)
                {
                    // Strictly honor --single-argument: do NOT fall back to scanning later args if rejected.
                    return ExtractFromSingle(trimmed, true);
                }

                // Loop 1: strictly prefer microsoft-edge: / microsoft-edge-holographic: payloads.
                string extracted = ExtractFromSingle(trimmed, false);
                if (!string.IsNullOrEmpty(extracted))
                {
                    return extracted;
                }
            }

            if (afterSingleArg)
            {
                return null;
            }

            // Loop 2: allow direct http/https URL argument (e.g. IFEO invocation with URL).
            for (int i = 0; i < args.Length; i++)
            {
                string raw = args[i];
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                string trimmed = raw.Trim();
                if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    string validated = ValidateFinalHttpUrl(trimmed);
                    if (!string.IsNullOrEmpty(validated))
                    {
                        return validated;
                    }
                }
            }

            return null;
        }

        public static string ExtractFromRawCommandLine(string restAfterFlags)
        {
            if (string.IsNullOrWhiteSpace(restAfterFlags))
            {
                return null;
            }

            string trimmed = restAfterFlags.Trim();

            // Match --single-argument strictly as an unquoted standalone flag token.
            int payloadStart = FindStandaloneFlagPayloadStart(trimmed, "--single-argument");
            if (payloadStart >= 0)
            {
                string payload = (payloadStart < trimmed.Length) ? trimmed.Substring(payloadStart).Trim() : string.Empty;
                payload = StripMatchingOuterQuotes(payload);
                return ExtractFromSingle(payload, true);
            }

            return ExtractFromArgs(SplitCommandLine(trimmed));
        }

        private static int FindStandaloneFlagPayloadStart(string text, string flag)
        {
            bool inQuotes = false;
            int i = 0;
            int n = text.Length;
            while (i < n)
            {
                char c = text[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    i++;
                    continue;
                }

                if (!inQuotes && (i == 0 || char.IsWhiteSpace(text[i - 1])))
                {
                    if (i + flag.Length <= n &&
                        string.Compare(text, i, flag, 0, flag.Length, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        int after = i + flag.Length;
                        if (after == n || char.IsWhiteSpace(text[after]))
                        {
                            return after;
                        }
                    }
                }

                i++;
            }

            return -1;
        }

        public static string ExtractFromSingle(string input, bool requireEdgePrefixOrHttp)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            string trimmed = StripMatchingOuterQuotes(input.Trim());
            if (ContainsDangerousControlChars(trimmed) || trimmed.Length > MaxUrlLength)
            {
                return null;
            }

            string matchedPrefix = null;
            for (int i = 0; i < EdgePrefixes.Length; i++)
            {
                if (trimmed.StartsWith(EdgePrefixes[i], StringComparison.OrdinalIgnoreCase))
                {
                    matchedPrefix = EdgePrefixes[i];
                    break;
                }
            }

            if (matchedPrefix == null)
            {
                if (requireEdgePrefixOrHttp)
                {
                    if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        return ValidateFinalHttpUrl(trimmed);
                    }
                }
                return null;
            }

            string rest = trimmed.Substring(matchedPrefix.Length).Trim();
            if (string.IsNullOrEmpty(rest))
            {
                return null;
            }

            // Strip leading slashes introduced by microsoft-edge:// or microsoft-edge:///
            bool hadDoubleSlash = false;
            if (rest.StartsWith("///", StringComparison.Ordinal))
            {
                hadDoubleSlash = true;
                rest = rest.Substring(3).Trim();
            }
            else if (rest.StartsWith("//", StringComparison.Ordinal))
            {
                hadDoubleSlash = true;
                rest = rest.Substring(2).Trim();
            }

            if (string.IsNullOrEmpty(rest))
            {
                return null;
            }

            // Direct http:// or https:// after microsoft-edge: / microsoft-edge://
            if (rest.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                rest.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return ValidateFinalHttpUrl(rest);
            }

            // Wrapper query form: ?launchContext1=...&url=https%3A%2F%2F...
            if (rest.StartsWith("?", StringComparison.Ordinal))
            {
                return ExtractUrlFromQueryString(rest.Substring(1));
            }

            // Reject explicit non-http(s) schemes like javascript:, file:, edge:, ms-settings:, data:
            if (HasExplicitScheme(rest))
            {
                return null;
            }

            // Reject flags or paths starting with - or / or \
            if (rest.StartsWith("-", StringComparison.Ordinal) ||
                rest.StartsWith("/", StringComparison.Ordinal) ||
                rest.StartsWith("\\", StringComparison.Ordinal))
            {
                return null;
            }

            // Some wrappers omit '?' before url=
            if (rest.StartsWith("url=", StringComparison.OrdinalIgnoreCase))
            {
                string fromParam = DecodeBounded(rest.Substring(4));
                return ValidateFinalHttpUrl(fromParam);
            }

            // Bare host form: microsoft-edge://example.com/path or microsoft-edge:example.com/path
            if (hadDoubleSlash || BareHostRegex.IsMatch(rest))
            {
                if (BareHostRegex.IsMatch(rest))
                {
                    return ValidateFinalHttpUrl("https://" + rest);
                }
            }

            return null;
        }

        private static string ExtractUrlFromQueryString(string query)
        {
            if (string.IsNullOrEmpty(query))
            {
                return null;
            }

            int pos = 0;
            while (pos < query.Length)
            {
                int amp = query.IndexOf('&', pos);
                int segmentEnd = (amp >= 0) ? amp : query.Length;
                int eq = query.IndexOf('=', pos);

                if (eq > pos && eq < segmentEnd)
                {
                    string key = query.Substring(pos, eq - pos).Trim();
                    if (string.Equals(key, "url", StringComparison.OrdinalIgnoreCase))
                    {
                        string valStart = query.Substring(eq + 1);
                        if (valStart.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                            valStart.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        {
                            string candidate = TrimOuterLauncherParams(valStart);
                            string validRaw = ValidateFinalHttpUrl(candidate);
                            if (!string.IsNullOrEmpty(validRaw))
                            {
                                return validRaw;
                            }
                        }
                        else
                        {
                            string encodedVal = query.Substring(eq + 1, segmentEnd - (eq + 1));
                            string decoded = DecodeBounded(encodedVal);
                            string validDecoded = ValidateFinalHttpUrl(decoded);
                            if (!string.IsNullOrEmpty(validDecoded))
                            {
                                return validDecoded;
                            }
                        }
                    }
                }

                if (amp < 0)
                {
                    break;
                }
                pos = amp + 1;
            }

            return null;
        }

        private static string TrimOuterLauncherParams(string rawHttpValue)
        {
            // Never strip inside #fragment.
            int hashIdx = rawHttpValue.IndexOf('#');
            string beforeHash = (hashIdx >= 0) ? rawHttpValue.Substring(0, hashIdx) : rawHttpValue;
            string fragment = (hashIdx >= 0) ? rawHttpValue.Substring(hashIdx) : string.Empty;

            // Only strip clearly Edge-specific wrapper suffixes (&launchContext, &ocid=, &cvid=).
            // Do NOT strip &source= since legitimate target URLs frequently carry it.
            string[] outerMarkers = new string[]
            {
                "&launchContext",
                "&ocid=",
                "&cvid="
            };

            int cutIndex = beforeHash.Length;
            for (int i = 0; i < outerMarkers.Length; i++)
            {
                int idx = beforeHash.IndexOf(outerMarkers[i], StringComparison.OrdinalIgnoreCase);
                if (idx > 0 && idx < cutIndex)
                {
                    cutIndex = idx;
                }
            }

            return beforeHash.Substring(0, cutIndex) + fragment;
        }

        private static string DecodeBounded(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            string current = value.Trim();
            for (int pass = 0; pass < MaxDecodePasses; pass++)
            {
                if (current.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    current.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                // Preserve encoded quotes (%22) so legitimate quoted search queries aren't rejected as raw quote injection.
                string protectedQuotes = current.Replace("%22", "__ER_Q22__").Replace("%2522", "__ER_Q22__");
                string next;
                try
                {
                    next = Uri.UnescapeDataString(protectedQuotes);
                }
                catch (UriFormatException)
                {
                    return null;
                }

                next = next.Replace("__ER_Q22__", "%22").Trim();
                if (string.Equals(next, current, StringComparison.Ordinal))
                {
                    break;
                }
                current = next;
            }

            return current;
        }

        public static string ValidateFinalHttpUrl(string candidate)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                return null;
            }

            string trimmed = candidate.Trim();
            if (trimmed.Length > MaxUrlLength)
            {
                return null;
            }

            if (ContainsDangerousControlChars(trimmed))
            {
                return null;
            }

            // Reject literal double quotes, leading flags, or trailing backslash (which escapes closing quote).
            if (trimmed.IndexOf('"') >= 0 || trimmed.StartsWith("-", StringComparison.Ordinal))
            {
                return null;
            }

            // Percent-encode raw backslashes outside authority? Safer: reject backslashes in authority and encode trailing backslash.
            int schemeEnd = trimmed.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd < 0)
            {
                return null;
            }

            string schemePart = trimmed.Substring(0, schemeEnd);
            if (!string.Equals(schemePart, "http", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(schemePart, "https", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string afterScheme = trimmed.Substring(schemeEnd + 3);
            if (afterScheme.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                afterScheme.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                afterScheme.StartsWith("/", StringComparison.Ordinal) ||
                afterScheme.StartsWith("\\", StringComparison.Ordinal))
            {
                return null;
            }

            int authEnd = afterScheme.IndexOfAny(new char[] { '/', '?', '#' });
            string authority = (authEnd >= 0) ? afterScheme.Substring(0, authEnd) : afterScheme;
            if (string.IsNullOrEmpty(authority) ||
                authority.IndexOf('\\') >= 0 ||
                authority.EndsWith(":", StringComparison.Ordinal))
            {
                return null;
            }

            // Encode any literal backslash in path/query/fragment so CommandLineToArgvW can never escape closing quote.
            if (trimmed.IndexOf('\\') >= 0)
            {
                trimmed = trimmed.Replace("\\", "%5C");
            }

            Uri parsed;
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out parsed))
            {
                return null;
            }

            if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
            {
                return null;
            }

            if (string.IsNullOrEmpty(parsed.Host))
            {
                return null;
            }

            if (parsed.Host.IndexOf(':') >= 0 && !parsed.Host.StartsWith("[", StringComparison.Ordinal))
            {
                return null;
            }

            return trimmed;
        }

        private static bool HasExplicitScheme(string value)
        {
            int colon = value.IndexOf(':');
            if (colon <= 0)
            {
                return false;
            }

            int slash = value.IndexOf('/');
            int question = value.IndexOf('?');
            if ((slash >= 0 && slash < colon) || (question >= 0 && question < colon))
            {
                return false;
            }

            string before = value.Substring(0, colon);
            for (int i = 0; i < before.Length; i++)
            {
                char c = before[i];
                if (i == 0 && !char.IsLetter(c))
                {
                    return false;
                }
                if (!(char.IsLetterOrDigit(c) || c == '+' || c == '-' || c == '.'))
                {
                    return false;
                }
            }

            if (BareHostRegex.IsMatch(value))
            {
                return false;
            }

            return true;
        }

        private static bool ContainsDangerousControlChars(string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c < 0x20 || c == 0x7F)
                {
                    return true;
                }
            }
            return false;
        }

        private static string StripMatchingOuterQuotes(string value)
        {
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
            {
                return value.Substring(1, value.Length - 2).Trim();
            }
            return value;
        }

        public static string[] SplitCommandLine(string commandLine)
        {
            List<string> results = new List<string>();
            if (string.IsNullOrWhiteSpace(commandLine))
            {
                return results.ToArray();
            }

            int i = 0;
            int n = commandLine.Length;
            while (i < n)
            {
                while (i < n && char.IsWhiteSpace(commandLine[i]))
                {
                    i++;
                }
                if (i >= n)
                {
                    break;
                }

                bool inQuotes = false;
                StringBuilder sb = new StringBuilder();
                while (i < n)
                {
                    char c = commandLine[i];
                    if (c == '\\')
                    {
                        int bsCount = 0;
                        while (i < n && commandLine[i] == '\\')
                        {
                            bsCount++;
                            i++;
                        }
                        if (i < n && commandLine[i] == '"')
                        {
                            sb.Append('\\', bsCount / 2);
                            if ((bsCount % 2) == 1)
                            {
                                sb.Append('"');
                                i++;
                            }
                            else
                            {
                                inQuotes = !inQuotes;
                                i++;
                            }
                        }
                        else
                        {
                            sb.Append('\\', bsCount);
                        }
                        continue;
                    }
                    if (c == '"')
                    {
                        inQuotes = !inQuotes;
                        i++;
                        continue;
                    }
                    if (!inQuotes && char.IsWhiteSpace(c))
                    {
                        break;
                    }
                    sb.Append(c);
                    i++;
                }

                results.Add(sb.ToString());
            }

            return results.ToArray();
        }
    }
}
