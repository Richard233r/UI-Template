using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace UiTemplate
{
    // 单实例守卫：重复打开时激活已有窗口；新版本启动时顶替关闭更低版本的旧实例。
    internal static class InstanceGuard
    {
        private const string AppId = "UiTemplate";
        private const string DisplayName = "UI模板3.0";

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);
        private const int SW_RESTORE = 9;

        // 返回 0 继续启动；非 0 表示本进程应退出。
        public static int Check(string[] args)
        {
            if (Array.IndexOf(args, "--verify") >= 0) return 0;

            Version current = Assembly.GetExecutingAssembly().GetName().Version;
            Process blocker = null;
            Process older = null;
            Process self = Process.GetCurrentProcess();

            foreach (var p in Process.GetProcesses())
            {
                if (p.Id == self.Id) continue;
                try
                {
                    var fi = FileVersionInfo.GetVersionInfo(p.MainModule.FileName);
                    bool match = string.Equals(fi.ProductName, AppId, StringComparison.Ordinal)
                              || string.Equals(fi.FileDescription, DisplayName, StringComparison.Ordinal);
                    if (!match) continue;
                    Version other;
                    if (!Version.TryParse(fi.ProductVersion, out other)) other = new Version(0, 0, 0, 0);
                    if (other < current) older = p;
                    else blocker = p;
                }
                catch { }
            }

            if (blocker != null)
            {
                Activate(blocker);
                return 2;
            }
            if (older != null) Close(older);
            return 0;
        }

        private static void Activate(Process p)
        {
            try
            {
                IntPtr h = p.MainWindowHandle;
                if (h == IntPtr.Zero) return;
                if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
                SetForegroundWindow(h);
            }
            catch { }
        }

        private static void Close(Process p)
        {
            try { p.CloseMainWindow(); } catch { }
            if (!p.WaitForExit(3000)) { try { p.Kill(); } catch { } }
        }
    }
}
