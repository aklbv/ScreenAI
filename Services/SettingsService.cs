using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;
using ScreenAI.Models;

namespace ScreenAI.Services;

public sealed class SettingsService
{
    private const string AppName = "ScreenAI";
    private const string RunRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private readonly string _configPath;

    public bool IsPortable { get; }

    public SettingsService(bool isPortable)
    {
        IsPortable = isPortable;
        string baseDir = isPortable
            ? AppContext.BaseDirectory
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);

        Directory.CreateDirectory(baseDir);
        _configPath = Path.Combine(baseDir, "settings.json");
    }

    public AppSettings Load()
    {
        if (!File.Exists(_configPath))
            return new AppSettings();

        try
        {
            string json = File.ReadAllText(_configPath, Encoding.UTF8);
            var options = new JsonSerializerOptions
            {
                NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
            };
            return JsonSerializer.Deserialize<AppSettings>(json, options) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
        };
        string json = JsonSerializer.Serialize(settings, options);
        File.WriteAllText(_configPath, json, Encoding.UTF8);
        SyncStartupRegistry(settings.RunOnStartup);
    }

    public static string ProtectApiKey(string plainApiKey)
    {
        if (string.IsNullOrWhiteSpace(plainApiKey))
            return string.Empty;

        byte[] plainBytes = Encoding.UTF8.GetBytes(plainApiKey.Trim());
        byte[] entropy = Encoding.UTF8.GetBytes("ScreenAI.DPAPI.v1");
        byte[] cipherBytes = ProtectedData.Protect(plainBytes, entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(cipherBytes);
    }

    public static string UnprotectApiKey(string encryptedBase64)
    {
        if (string.IsNullOrWhiteSpace(encryptedBase64))
            return string.Empty;

        try
        {
            byte[] cipherBytes = Convert.FromBase64String(encryptedBase64);
            byte[] entropy = Encoding.UTF8.GetBytes("ScreenAI.DPAPI.v1");
            byte[] plainBytes = ProtectedData.Unprotect(cipherBytes, entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return string.Empty;
        }
    }

    private void SyncStartupRegistry(bool enable)
    {
        if (IsPortable) return;

        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, writable: true);
            if (key is null) return;

            if (enable)
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exePath))
                    key.SetValue(AppName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(AppName, throwOnMissingValue: false);
            }
        }
        catch { }
    }
}
