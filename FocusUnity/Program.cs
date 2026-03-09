using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Linq;
using System.Threading;

class FocusUnity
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

    static void Main(string[] args)
    {
        string targetFilter = args.Length > 0 ? args[0] : "";
        
        // 1. Find Unity more precisely
        var processes = Process.GetProcessesByName("Unity");
        var p = processes.FirstOrDefault(x => !string.IsNullOrEmpty(x.MainWindowTitle) && x.MainWindowTitle.Contains(targetFilter));
        
        if (p == null) {
            Console.Error.WriteLine("Error: Unity Editor not found for target: " + targetFilter);
            Environment.Exit(1);
        }

        IntPtr handle = p.MainWindowHandle;

        // 2. Restore if minimized
        if (IsIconic(handle)) {
            ShowWindow(handle, SW_RESTORE);
            Thread.Sleep(100);
        }

        // 3. Bring to front
        SetForegroundWindow(handle);
        Thread.Sleep(100);

        // 4. Send targeted "Wake Up" messages directly to the window handle
        // WM_ACTIVATE tells Unity it is now the active window
        PostMessage(handle, WM_ACTIVATE, WA_ACTIVE, IntPtr.Zero);
        
        // 5. Harmless key poke (Shift) to trigger internal Unity asset check
        // This is much safer than mouse_event clicks which can hit other apps
        keybd_event(VK_SHIFT, 0, 0, 0); 
        Thread.Sleep(10);
        keybd_event(VK_SHIFT, 0, KEYEVENTF_KEYUP, 0);

        Console.WriteLine("Successfully poked Unity focus.");
    }
}
