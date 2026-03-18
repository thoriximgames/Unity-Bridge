using System;
using System.IO;
using System.Linq;
using UnityBridge.Protocol;

namespace UnityBridge.Modules
{
    public class TailLogAnalyzer : ILogAnalyzer
    {
        private const int TailWindowBytes = 65536;

        public LogStatus Analyze(string logPath, out string errorDetails)
        {
            errorDetails = "";
            if (string.IsNullOrEmpty(logPath) || !File.Exists(logPath)) return LogStatus.NoLog;

            try
            {
                using (var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long bytesToRead = Math.Min(fs.Length, TailWindowBytes);
                    if (bytesToRead > 0)
                    {
                        fs.Seek(-bytesToRead, SeekOrigin.End);
                    }

                    using (var reader = new StreamReader(fs))
                    {
                        string logs = reader.ReadToEnd();
                        string normalized = logs.Replace("\r\n", "\n");

                        int lastCompiling = normalized.LastIndexOf("Compiling Scripts...", StringComparison.Ordinal);
                        int lastError = Math.Max(
                            normalized.LastIndexOf("error CS", StringComparison.Ordinal),
                            normalized.LastIndexOf("Compilation failed", StringComparison.Ordinal));
                        int lastSuccess = GetLastSuccessMarkerIndex(normalized);

                        if (lastCompiling >= 0 && lastCompiling > lastSuccess && lastCompiling > lastError)
                        {
                            return LogStatus.Compiling;
                        }

                        if (lastError >= 0 && lastError > lastSuccess)
                        {
                            var lines = normalized.Split('\n');
                            var errors = lines.Where(l => l.Contains("error CS", StringComparison.Ordinal))
                                .Reverse()
                                .Distinct()
                                .Take(8)
                                .Reverse();

                            errorDetails = string.Join(Environment.NewLine, errors.Select(e => e.Trim()));
                            if (string.IsNullOrWhiteSpace(errorDetails))
                            {
                                errorDetails = "Compilation failed. Open the Unity Console for the full compiler output.";
                            }

                            return LogStatus.Error;
                        }

                        return LogStatus.Ready;
                    }
                }
            }
            catch (Exception e)
            {
                errorDetails = e.Message;
                return LogStatus.NoLog;
            }
        }

        private static int GetLastSuccessMarkerIndex(string logs)
        {
            int[] successMarkers =
            {
                logs.LastIndexOf("Finished compiling scripts", StringComparison.Ordinal),
                logs.LastIndexOf("Compilation succeeded", StringComparison.Ordinal),
                logs.LastIndexOf("Mono: successfully reloaded assembly", StringComparison.Ordinal),
                logs.LastIndexOf("Domain Reload Profiling:", StringComparison.Ordinal),
                logs.LastIndexOf("Asset Pipeline Refresh", StringComparison.Ordinal)
            };

            return successMarkers.Max();
        }
    }
}
