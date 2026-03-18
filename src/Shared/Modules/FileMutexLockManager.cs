using System;
using System.IO;
using System.Threading;
using UnityBridge.Protocol;

namespace UnityBridge.Modules
{
    public class FileMutexLockManager : ILockManager
    {
        private FileStream? _lockFile;
        private string? _lockPath;

        public bool AcquireLock(string projectName)
        {
            _lockPath = Path.Combine(Path.GetTempPath(), $"gemini_unity_{projectName}.lock");
            try
            {
                _lockFile = new FileStream(_lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
        }

        public void ReleaseLock()
        {
            if (_lockFile != null)
            {
                _lockFile.Close();
                _lockFile.Dispose();
                _lockFile = null;
            }
        }
    }
}