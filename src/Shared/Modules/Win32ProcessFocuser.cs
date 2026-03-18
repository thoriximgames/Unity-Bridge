using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using UnityBridge.Protocol;

namespace UnityBridge.Modules
{
    public class Win32ProcessFocuser : IProcessFocuser
    {
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

        const int SW_RESTORE = 9;
        const uint WM_ACTIVATE = 0x0006;
        static readonly IntPtr WA_ACTIVE = (IntPtr)1;
        const byte VK_SHIFT = 0x10;
        const uint KEYEVENTF_KEYUP = 0x0002;

        public bool FocusProcess(int pid)
        {
            try
            {
                Process p = Process.GetProcessById(pid);
                return FocusHandle(p.MainWindowHandle);
            }
            catch { return false; }
        }

        public bool FocusProcessByName(string processName)
        {
            try
            {
                Process[] processes = Process.GetProcessesByName(processName);
                if (processes.Length == 0) return false;

                foreach (Process p in processes)
                {
                    if (p.MainWindowHandle != IntPtr.Zero)
                    {
                        if (FocusHandle(p.MainWindowHandle))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
            catch { return false; }
        }

        private bool FocusHandle(IntPtr handle)
        {
            try
            {
                if (handle == IntPtr.Zero) return false;

                if (IsIconic(handle))
                {
                    ShowWindow(handle, SW_RESTORE);
                    Thread.Sleep(100);
                }

                SetForegroundWindow(handle);
                Thread.Sleep(100);

                PostMessage(handle, WM_ACTIVATE, WA_ACTIVE, IntPtr.Zero);

                keybd_event(VK_SHIFT, 0, 0, 0);
                Thread.Sleep(10);
                keybd_event(VK_SHIFT, 0, KEYEVENTF_KEYUP, 0);

                return true;
            }
            catch { return false; }
        }
    }
}
