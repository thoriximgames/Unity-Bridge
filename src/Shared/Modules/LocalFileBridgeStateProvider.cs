using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using UnityBridge.Protocol;

namespace UnityBridge.Modules
{
    public class LocalFileBridgeStateProvider : IBridgeStateProvider
    {
        private string? _logPath;
        private int _port;
        private int _pid;
        private bool _isValid;

        public LocalFileBridgeStateProvider(string stateFilePath)
        {
            if (!File.Exists(stateFilePath))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(stateFilePath);
                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    JsonElement root = doc.RootElement;
                    _port = root.GetProperty("port").GetInt32();
                    _pid = root.GetProperty("pid").GetInt32();
                    _logPath = root.GetProperty("logPath").GetString();
                }

                _isValid = _port > 0
                    && _pid > 0
                    && !string.IsNullOrWhiteSpace(_logPath)
                    && File.Exists(_logPath)
                    && IsProcessAlive(_pid);
            }
            catch
            {
                _isValid = false;
            }
        }

        public string GetLogPath() => _logPath ?? "";
        public int GetPort() => _port;
        public int GetPid() => _pid;
        public bool IsStateValid() => _isValid;

        private static bool IsProcessAlive(int pid)
        {
            try
            {
                Process process = Process.GetProcessById(pid);
                return !process.HasExited;
            }
            catch
            {
                return false;
            }
        }
    }
}
