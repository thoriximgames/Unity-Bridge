using System;
using UnityBridge.Protocol;

namespace UnityBridge.Modules
{
    public interface IBridgeTask
    {
        string Name { get; }
        bool RequiresDispatch { get; }
        BridgeTaskExecutionResult Execute(ICommandSender sender, IBridgeStateProvider state);
    }

    public sealed class BridgeTaskExecutionResult
    {
        public BridgeTaskExecutionResult(BridgeExitCode exitCode, BridgePipelineStatus status, string summary, string details = "")
        {
            ExitCode = exitCode;
            Status = status;
            Summary = summary;
            Details = details;
        }

        public BridgeExitCode ExitCode { get; }
        public BridgePipelineStatus Status { get; }
        public string Summary { get; }
        public string Details { get; }

        public static BridgeTaskExecutionResult Success(string summary, string details = "")
        {
            return new BridgeTaskExecutionResult(BridgeExitCode.Success, BridgePipelineStatus.Ready, summary, details);
        }

        public static BridgeTaskExecutionResult Failure(BridgeExitCode exitCode, BridgePipelineStatus status, string summary, string details = "")
        {
            return new BridgeTaskExecutionResult(exitCode, status, summary, details);
        }
    }

    public sealed class VerifyBridgeTask : IBridgeTask
    {
        public string Name => "verify";
        public bool RequiresDispatch => false;

        public BridgeTaskExecutionResult Execute(ICommandSender sender, IBridgeStateProvider state)
        {
            return BridgeTaskExecutionResult.Success("[BRIDGE] Verification succeeded.");
        }
    }

    public sealed class SendBridgeCommandTask : IBridgeTask
    {
        private readonly string _command;
        private readonly string _payload;

        public SendBridgeCommandTask(string command, string payload)
        {
            _command = command;
            _payload = string.IsNullOrWhiteSpace(payload) ? "{}" : payload;
        }

        public string Name => $"send:{_command}";
        public bool RequiresDispatch => true;

        public BridgeTaskExecutionResult Execute(ICommandSender sender, IBridgeStateProvider state)
        {
            string response = sender.SendCommand(state.GetPort(), _command, _payload);
            if (response.StartsWith("Error sending request:", StringComparison.Ordinal))
            {
                return BridgeTaskExecutionResult.Failure(
                    BridgeExitCode.CommandFailure,
                    BridgePipelineStatus.CommandFailure,
                    $"[BRIDGE] Command dispatch failed for '{_command}'.",
                    response);
            }

            return BridgeTaskExecutionResult.Success($"[BRIDGE] Command '{_command}' succeeded.", response);
        }
    }
}
