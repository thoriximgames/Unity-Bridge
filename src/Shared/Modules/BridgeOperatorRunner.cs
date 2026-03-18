using System;
using System.IO;
using System.Threading;
using UnityBridge.Protocol;

namespace UnityBridge.Modules
{
    public sealed class BridgeOperatorContext
    {
        public string ProjectDir { get; init; } = "";
        public string ProjectName { get; init; } = "";
        public IBridgeStateProvider State { get; init; } = default!;
        public ILockManager LockManager { get; init; } = default!;
        public IProcessFocuser Focuser { get; init; } = default!;
        public ILogAnalyzer Analyzer { get; init; } = default!;
        public ICommandSender Sender { get; init; } = default!;
    }

    public static class BridgeOperatorRunner
    {
        public static int Run(string[] args)
        {
            if (!TryParseTask(args, out IBridgeTask task, out string error))
            {
                Console.Error.WriteLine(error);
                PrintUsage();
                return (int)BridgeExitCode.CommandFailure;
            }

            var context = CreateDefaultContext(Directory.GetCurrentDirectory());
            return RunTask(context, task);
        }

        public static int RunTask(BridgeOperatorContext context, IBridgeTask task)
        {
            Console.WriteLine($"[BRIDGE] Starting {task.Name} in {context.ProjectName}");

            while (!context.LockManager.AcquireLock(context.ProjectName))
            {
                Console.WriteLine("[BRIDGE] Waiting for project-local lock...");
                Thread.Sleep(2000);
            }

            try
            {
                UnityEditorPipelineResult pipeline = UnityEditorPipeline.Stabilize(
                    context.State,
                    context.Focuser,
                    context.Analyzer,
                    context.Sender);

                PrintPipelineResult(pipeline);
                if (!pipeline.IsSuccess)
                {
                    return (int)pipeline.ExitCode;
                }

                BridgeTaskExecutionResult taskResult = task.Execute(context.Sender, context.State);
                PrintTaskResult(taskResult, task.RequiresDispatch);
                return (int)taskResult.ExitCode;
            }
            finally
            {
                context.LockManager.ReleaseLock();
            }
        }

        public static BridgeOperatorContext CreateDefaultContext(string projectDir)
        {
            string projectName = new DirectoryInfo(projectDir).Name;
            string statePath = Path.Combine(projectDir, ".gemini", "bridge_state.json");

            return new BridgeOperatorContext
            {
                ProjectDir = projectDir,
                ProjectName = projectName,
                State = new LocalFileBridgeStateProvider(statePath),
                LockManager = new FileMutexLockManager(),
                Focuser = new Win32ProcessFocuser(),
                Analyzer = new TailLogAnalyzer(),
                Sender = new HttpCommandSender()
            };
        }

        private static bool TryParseTask(string[] args, out IBridgeTask task, out string error)
        {
            task = default!;
            error = "";

            if (args.Length == 0)
            {
                error = "[BRIDGE] Error: No task specified.";
                return false;
            }

            string verb = args[0];
            if (verb.Equals("verify", StringComparison.OrdinalIgnoreCase))
            {
                task = new VerifyBridgeTask();
                return true;
            }

            if (verb.Equals("send", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length < 2)
                {
                    error = "[BRIDGE] Error: No command specified for send.";
                    return false;
                }

                string payload = args.Length > 2 ? args[2] : "{}";
                task = new SendBridgeCommandTask(args[1], payload);
                return true;
            }

            if (verb.Equals("help", StringComparison.OrdinalIgnoreCase) || verb.Equals("--help", StringComparison.OrdinalIgnoreCase) || verb.Equals("-h", StringComparison.OrdinalIgnoreCase))
            {
                error = "";
                return false;
            }

            string legacyPayload = args.Length > 1 ? args[1] : "{}";
            task = new SendBridgeCommandTask(verb, legacyPayload);
            return true;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("Usage:");
            Console.WriteLine("  BridgeClient verify");
            Console.WriteLine("  BridgeClient send <command> [payload_json]");
            Console.WriteLine("  BridgeClient <legacyCommand> [payload_json]");
        }

        private static void PrintPipelineResult(UnityEditorPipelineResult result)
        {
            Console.WriteLine($"[BRIDGE] Stage: {result.Stage}");
            Console.WriteLine($"[BRIDGE] Status: {result.Status}");
            Console.WriteLine(result.Summary);
            if (!string.IsNullOrWhiteSpace(result.Details))
            {
                Console.WriteLine(result.Details);
            }
        }

        private static void PrintTaskResult(BridgeTaskExecutionResult result, bool includeStatusHeader)
        {
            if (includeStatusHeader)
            {
                Console.WriteLine($"[BRIDGE] Status: {result.Status}");
            }

            Console.WriteLine(result.Summary);
            if (!string.IsNullOrWhiteSpace(result.Details))
            {
                Console.WriteLine(result.Details);
            }
        }
    }
}
