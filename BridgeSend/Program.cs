using System;
using System.IO;
using UnityBridge.Protocol;
using UnityBridge.Modules;

class BridgeSend
{
    static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Usage: BridgeSend <command> [payload_json]");
            return (int)BridgeExitCode.CommandFailure;
        }

        string command = args[0];
        string payload = args.Length > 1 ? args[1] : "{}";

        string statePath = Path.Combine(Directory.GetCurrentDirectory(), ".gemini", "bridge_state.json");
        IBridgeStateProvider state = new LocalFileBridgeStateProvider(statePath);
        ICommandSender sender = new HttpCommandSender();

        Console.Error.WriteLine("[BRIDGE] Warning: BridgeSend is a raw troubleshooting path and does not run the canonical pipeline.");

        if (!state.IsStateValid())
        {
            Console.Error.WriteLine("[BRIDGE] Error: State invalid, stale, or .gemini/bridge_state.json missing.");
            return (int)BridgeExitCode.InvalidState;
        }

        string response = sender.SendCommand(state.GetPort(), command, payload);
        if (response.StartsWith("Error sending request:", StringComparison.Ordinal))
        {
            Console.Error.WriteLine($"[BRIDGE] {response}");
            return (int)BridgeExitCode.CommandFailure;
        }

        Console.WriteLine(response);
        return (int)BridgeExitCode.Success;
    }
}
