using Microsoft.Win32;
using System;

namespace TunnelSafetyDashboardWPF
{
    using Microsoft.Win32;

    internal static class AutoStartHelper
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "TunnelSafetyDashboard";

        public static void Enable()
        {
            string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule!.FileName!;
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true)
                         ?? Registry.CurrentUser.CreateSubKey(RunKey);
            key!.SetValue(AppName, $"\"{exePath}\"");
        }

        public static void Disable()
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            key?.DeleteValue(AppName, false);
        }

        public static bool IsEnabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
            var val = key?.GetValue(AppName) as string;
            if (string.IsNullOrWhiteSpace(val)) return false;

            string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule!.FileName!;
            return val.Trim('"').Equals(exePath, StringComparison.OrdinalIgnoreCase);
        }

    }
}
