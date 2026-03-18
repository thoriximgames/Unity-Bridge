using System;
using System.IO;
using UnityBridge.Protocol;
using UnityBridge.Modules;

class FocusUnity
{
    static void Main(string[] args)
    {
        string statePath = Path.Combine(Directory.GetCurrentDirectory(), ".gemini", "bridge_state.json");
        IBridgeStateProvider state = new LocalFileBridgeStateProvider(statePath);
        IProcessFocuser focuser = new Win32ProcessFocuser();

        if (!state.IsStateValid())
        {
            if (focuser.FocusProcessByName("Unity"))
            {
                Console.WriteLine("Successfully poked Unity focus by name.");
                return;
            }
            else
            {
                Console.Error.WriteLine("Error: .gemini/bridge_state.json not found or invalid, and could not focus Unity by name.");
                Environment.Exit(1);
            }
        }

        if (focuser.FocusProcess(state.GetPid()))
        {
            Console.WriteLine("Successfully poked Unity focus.");
        }
        else
        {
            Console.Error.WriteLine($"Error: Could not focus Unity process with PID {state.GetPid()}");
            Environment.Exit(1);
        }
    }
}
