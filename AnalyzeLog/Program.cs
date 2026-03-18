using UnityBridge.Modules;

class AnalyzeLog
{
    static int Main()
    {
        return BridgeOperatorRunner.Run(new[] { "verify" });
    }
}
