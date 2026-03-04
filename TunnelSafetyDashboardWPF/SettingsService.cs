using System;
using System.IO;
using System.Text.Json;

namespace TunnelSafetyDashboardWPF
{
    public static class SettingsService
    {
        // 1) Only build Options once
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        // 2) AppData\TunnelSafetyDashboardWPF
        private static readonly string AppDir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                         "TunnelSafetyDashboardWPF");

        private static string PathFor(string fileName)
        {
            Directory.CreateDirectory(AppDir);
            return Path.Combine(AppDir, fileName);
        }

        // 3) Generic load
        public static T? Load<T>(string fileName)
        {
            try
            {
                var path = PathFor(fileName);
                if (!File.Exists(path)) return default;
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<T>(json, JsonOptions);
            }
            catch
            {
                return default;
            }
        }

        // 4) Generic save
        public static void Save<T>(string fileName, T data)
        {
            var path = PathFor(fileName);
            var json = JsonSerializer.Serialize(data, JsonOptions);
            File.WriteAllText(path, json);
        }
    }
}
