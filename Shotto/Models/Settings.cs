using System;
using System.IO;
using Newtonsoft.Json;

namespace Shotto.Models
{
    public class AppSettings
    {
        public string HotkeyScreen { get; set; } = "Ctrl+Shift+S";
        public string HotkeyRegion { get; set; } = "Ctrl+Shift+A";
        public string SaveFolder { get; set; } = "";
        public string Format { get; set; } = "png";
        public int JpgQuality { get; set; } = 90;
        public bool AutoSave { get; set; } = false;
        public bool Notifications { get; set; } = true;

        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Shotto",
            "shotto.settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    return JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch { }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(SettingsPath);
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonConvert.SerializeObject(this, Formatting.Indented);
                File.WriteAllText(SettingsPath, json);
            }
            catch { }
        }

        public string GetEffectiveSaveFolder()
        {
            if (!string.IsNullOrWhiteSpace(SaveFolder) && Directory.Exists(SaveFolder))
                return SaveFolder;
            return Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        }

        public string GenerateFileName()
        {
            string ext = Format.ToLower() == "jpg" ? "jpg" : "png";
            return $"snap_{DateTime.Now:yyyyMMdd_HHmmss}.{ext}";
        }
    }
}
