namespace UnityBridge.Protocol
{
    public enum BridgePipelineStage
    {
        None = 0,
        AcquireLock = 1,
        ValidateState = 2,
        FocusEditor = 3,
        WaitForCompile = 4,
        VerifyEndpoint = 5,
        DispatchCommand = 6,
        Completed = 7
    }

    public enum BridgePipelineStatus
    {
        Ready = 0,
        Compiling = 1,
        Error = 2,
        NoLog = 3,
        InvalidState = 4,
        FocusFailure = 5,
        BridgeDead = 6,
        CommandFailure = 7
    }

    public interface IBridgeStateProvider
    {
        string GetLogPath();
        int GetPort();
        int GetPid();
        bool IsStateValid();
    }

    public interface ILockManager
    {
        bool AcquireLock(string projectName);
        void ReleaseLock();
    }

    public interface IProcessFocuser
    {
        bool FocusProcess(int pid);
        bool FocusProcessByName(string processName);
    }

    public enum LogStatus
    {
        Ready,
        Compiling,
        Error,
        NoLog
    }

    public enum BridgeExitCode
    {
        Success = 0,
        InvalidState = 1,
        FocusFailure = 2,
        CompilationError = 3,
        Timeout = 4,
        NoLog = 5,
        CommandFailure = 6,
        BridgeDead = 7
    }

    public interface ILogAnalyzer
    {
        LogStatus Analyze(string logPath, out string errorDetails);
    }

    public interface ICommandSender
    {
        string SendCommand(int port, string command, string payload);
    }
}
