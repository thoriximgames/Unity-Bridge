using System;
using System.Diagnostics;
using System.Threading;
using UnityBridge.Protocol;

namespace UnityBridge.Modules
{
    public sealed class UnityEditorPipelineResult
    {
        public UnityEditorPipelineResult(
            BridgeExitCode exitCode,
            BridgePipelineStatus status,
            BridgePipelineStage stage,
            string summary,
            string details = "")
        {
            ExitCode = exitCode;
            Status = status;
            Stage = stage;
            Summary = summary;
            Details = details;
        }

        public BridgeExitCode ExitCode { get; }
        public BridgePipelineStatus Status { get; }
        public BridgePipelineStage Stage { get; }
        public string Summary { get; }
        public string Details { get; }
        public bool IsSuccess => ExitCode == BridgeExitCode.Success;
    }

    public static class UnityEditorPipeline
    {
        public static UnityEditorPipelineResult Stabilize(
            IBridgeStateProvider state,
            IProcessFocuser focuser,
            ILogAnalyzer analyzer,
            ICommandSender sender,
            int timeoutMs = 30000,
            int pollIntervalMs = 2000)
        {
            if (!state.IsStateValid())
            {
                return new UnityEditorPipelineResult(
                    BridgeExitCode.InvalidState,
                    BridgePipelineStatus.InvalidState,
                    BridgePipelineStage.ValidateState,
                    "[BRIDGE] Error: State invalid, stale, or .gemini/bridge_state.json missing.");
            }

            if (!focuser.FocusProcess(state.GetPid()))
            {
                return new UnityEditorPipelineResult(
                    BridgeExitCode.FocusFailure,
                    BridgePipelineStatus.FocusFailure,
                    BridgePipelineStage.FocusEditor,
                    $"[BRIDGE] Error: Could not focus Unity process with PID {state.GetPid()}.");
            }

            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                string details;
                LogStatus status = analyzer.Analyze(state.GetLogPath(), out details);

                switch (status)
                {
                    case LogStatus.Compiling:
                        Thread.Sleep(pollIntervalMs);
                        continue;

                    case LogStatus.Error:
                        return new UnityEditorPipelineResult(
                            BridgeExitCode.CompilationError,
                            BridgePipelineStatus.Error,
                            BridgePipelineStage.WaitForCompile,
                            "[BRIDGE] COMPILATION ERROR:",
                            details);

                    case LogStatus.NoLog:
                        return new UnityEditorPipelineResult(
                            BridgeExitCode.NoLog,
                            BridgePipelineStatus.NoLog,
                            BridgePipelineStage.WaitForCompile,
                            "[BRIDGE] Error: Unity log is unavailable through project-local bridge state.",
                            details);

                    case LogStatus.Ready:
                        return VerifyBridgeEndpoint(state, sender);
                }

                Thread.Sleep(pollIntervalMs);
            }

            return new UnityEditorPipelineResult(
                BridgeExitCode.Timeout,
                BridgePipelineStatus.Compiling,
                BridgePipelineStage.WaitForCompile,
                "[BRIDGE] TIMEOUT: Unity failed to stabilize.");
        }

        private static UnityEditorPipelineResult VerifyBridgeEndpoint(IBridgeStateProvider state, ICommandSender sender)
        {
            string response = sender.SendCommand(state.GetPort(), "app.ping", "{}");
            if (response.StartsWith("Error sending request:", StringComparison.Ordinal) || !response.Contains("\"status\":\"success\"", StringComparison.Ordinal))
            {
                return new UnityEditorPipelineResult(
                    BridgeExitCode.BridgeDead,
                    BridgePipelineStatus.BridgeDead,
                    BridgePipelineStage.VerifyEndpoint,
                    "[BRIDGE] Error: Unity bridge endpoint is not reachable through project-local state.",
                    response);
            }

            return new UnityEditorPipelineResult(
                BridgeExitCode.Success,
                BridgePipelineStatus.Ready,
                BridgePipelineStage.Completed,
                "[BRIDGE] Unity is ready.");
        }
    }
}
