using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

class BridgeClient
{
    static int Main(string[] args)
    {
        if (args.Length < 1) return 0;
        string command = args[0];
        string payload = args.Length > 1 ? args[1] : "{}";
        string binDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
        string workspaceName = new DirectoryInfo(Directory.GetCurrentDirectory()).Name;

        Console.WriteLine("[BRIDGE] Starting Pipeline for: " + command);

        string lockPath = Path.Combine(Path.GetTempPath(), "gemini_unity_focus.lock");
        bool acquired = false;
        FileStream lockFile = null;

        try
        {
            while (!acquired)
            {
                try
                {
                    lockFile = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                    acquired = true;
                }
                catch (IOException)
                {
                    Console.WriteLine("[BRIDGE] Waiting for global focus lock...");
                    Thread.Sleep(2000);
                }
            }

            // 1. Focus Unity
            RunTool(Path.Combine(binDir, "FocusUnity.exe"), "\"" + workspaceName + "\"");

            // 2. Health Loop
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < 30000) // 30s timeout
            {
                string logStatus = RunTool(Path.Combine(binDir, "AnalyzeLog.exe"), "");
                
                if (logStatus.Contains("Status: Compiling"))
                {
                    Console.WriteLine("[BRIDGE] Unity is compiling... waiting.");
                    Thread.Sleep(2000);
                    continue;
                }

                if (logStatus.Contains("Status: Error"))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("[BRIDGE] COMPILATION ERROR DETECTED:");
                    Console.WriteLine(logStatus);
                    Console.ResetColor();
                    return 1; // Exit immediately on error so LLM can fix
                }

                if (logStatus.Contains("Status: Ready") || logStatus.Contains("Status: NoLog"))
                {
                    // 3. Send Command
                    string response = RunTool(Path.Combine(binDir, "BridgeSend.exe"), command + " " + (payload.Contains(" ") ? "\"" + payload.Replace("\"", "\\\"") + "\"" : payload));
                    Console.WriteLine(response);
                    return 0;
                }

                Thread.Sleep(1000);
            }

            Console.Error.WriteLine("[BRIDGE] TIMEOUT: Unity failed to stabilize.");
            return 1;
        }
        finally
        {
            if (lockFile != null)
            {
                lockFile.Close();
                lockFile.Dispose();
            }
        }
    }

    static string RunTool(string exe, string args)
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.CreateNoWindow = true;

            using (Process p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd();
                string error = p.StandardError.ReadToEnd();
                p.WaitForExit();
                return output + error;
            }
        }
        catch (Exception e)
        {
            return "Error running tool " + exe + ": " + e.Message;
        }
    }
}
