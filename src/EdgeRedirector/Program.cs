using System;
using EdgeRedirector.Shared;

namespace EdgeRedirector
{
    public static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                return 0;
            }

            // Strictly accept --ifeo ONLY as args[0] so protocol invocations can never switch into IFEO mode.
            if (string.Equals(args[0], "--ifeo", StringComparison.OrdinalIgnoreCase))
            {
                return HandleIfeoInvocation(Environment.CommandLine);
            }

            string targetUrl = UrlExtractor.ExtractFromArgs(args);
            if (string.IsNullOrEmpty(targetUrl))
            {
                return 1;
            }

            ConfigStore config = ConfigStore.LoadReadOnly();
            string err;
            if (!BrowserResolver.LaunchUrl(targetUrl, config, out err))
            {
                return 1;
            }

            return 0;
        }

        private static int HandleIfeoInvocation(string rawCommandLine)
        {
            string afterIfeo = ExtractRemainderAfterArg0AndIfeo(rawCommandLine);

            string rawEdgeCandidate = string.Empty;
            string restArgs = string.Empty;
            string trustedEdge = RegistryManager.FindEdgeExePath();

            if (!string.IsNullOrWhiteSpace(afterIfeo))
            {
                // Handle unquoted msedge.exe path with spaces if it matches known installed msedge.exe.
                if (!string.IsNullOrEmpty(trustedEdge) &&
                    afterIfeo.StartsWith(trustedEdge, StringComparison.OrdinalIgnoreCase) &&
                    (afterIfeo.Length == trustedEdge.Length || char.IsWhiteSpace(afterIfeo[trustedEdge.Length])))
                {
                    rawEdgeCandidate = trustedEdge;
                    restArgs = (afterIfeo.Length > trustedEdge.Length) ? afterIfeo.Substring(trustedEdge.Length).TrimStart() : string.Empty;
                }
                else
                {
                    SplitFirstToken(afterIfeo, out rawEdgeCandidate, out restArgs);
                }
            }

            // Strictly verify the passthrough target is a genuine Microsoft Edge executable (prevents arbitrary binary execution).
            string edgeExe = RegistryManager.IsTrustedEdgeExecutable(rawEdgeCandidate)
                ? BrowserResolver.NormalizePathSafe(rawEdgeCandidate)
                : trustedEdge;

            string[] restTokens = UrlExtractor.SplitCommandLine(restArgs);
            if (UrlExtractor.ShouldPassThroughIfeo(restTokens))
            {
                string passErr;
                return BrowserResolver.PassThroughToEdge(edgeExe, restArgs, out passErr) ? 0 : 1;
            }

            string targetUrl = UrlExtractor.ExtractFromRawCommandLine(restArgs);
            if (string.IsNullOrEmpty(targetUrl))
            {
                string passErr;
                return BrowserResolver.PassThroughToEdge(edgeExe, restArgs, out passErr) ? 0 : 1;
            }

            ConfigStore config = ConfigStore.LoadReadOnly();
            string err;
            if (!BrowserResolver.LaunchUrl(targetUrl, config, out err))
            {
                return 1;
            }
            return 0;
        }

        public static string ExtractRemainderAfterArg0AndIfeo(string rawCommandLine)
        {
            if (string.IsNullOrWhiteSpace(rawCommandLine))
            {
                return string.Empty;
            }

            string afterArg0;
            string arg0;
            SplitFirstToken(rawCommandLine, out arg0, out afterArg0);
            if (string.IsNullOrWhiteSpace(afterArg0))
            {
                return string.Empty;
            }

            string trimmed = afterArg0.TrimStart();
            const string flag = "--ifeo";
            if (!trimmed.StartsWith(flag, StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            int afterFlag = flag.Length;
            if (afterFlag < trimmed.Length && !char.IsWhiteSpace(trimmed[afterFlag]))
            {
                return string.Empty;
            }

            return (afterFlag < trimmed.Length) ? trimmed.Substring(afterFlag).TrimStart() : string.Empty;
        }

        public static void SplitFirstToken(string input, out string first, out string rest)
        {
            first = string.Empty;
            rest = string.Empty;
            if (string.IsNullOrWhiteSpace(input))
            {
                return;
            }

            string trimmed = input.TrimStart();
            if (trimmed[0] == '"')
            {
                int end = trimmed.IndexOf('"', 1);
                if (end > 1)
                {
                    first = trimmed.Substring(1, end - 1);
                    rest = (end + 1 < trimmed.Length) ? trimmed.Substring(end + 1).TrimStart() : string.Empty;
                    return;
                }
            }

            int i = 0;
            while (i < trimmed.Length && !char.IsWhiteSpace(trimmed[i]))
            {
                i++;
            }

            first = trimmed.Substring(0, i);
            rest = (i < trimmed.Length) ? trimmed.Substring(i).TrimStart() : string.Empty;
        }
    }
}
