using System.Text.Json;
using System.Text.Json.Serialization;

namespace DOSI.Core.System;

/// <summary>
/// Represents the basic system settings.
/// </summary>
public class SystemSettings
{
    [JsonPropertyName("appName")]
    public string AppName { get; set; } = "DAX.OSI";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0.0";
    
    [JsonPropertyName("defaultAccent")]
    public string DefaultAccent { get; set; } = "Blue";

    [JsonPropertyName("createdDate")]
    public DateTime CreatedDate { get; set; } = DateTime.Now;

    [JsonPropertyName("lastModifiedDate")]
    public DateTime LastModifiedDate { get; set; } = DateTime.Now;

    [JsonPropertyName("debugMode")]
    public bool DebugMode { get; set; }
}

public class SystemConfiguration
{
    private static SystemSettings? _currentSettings;
    private const string SettingsFileName = "SystemSettings.json";

    /// <summary>
    /// Gets the root DOSI folder path in the output directory.
    /// </summary>
    public static string DosiRootPath
    {
        get
        {
            var outputDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var dosiRootPath = Path.Combine(outputDirectory, "DOSI");
            return dosiRootPath;
        }
    }

    /// <summary>
    /// Creates the root DOSI folder in the output directory if it doesn't exist.
    /// </summary>
    /// <returns>The path to the DOSI folder.</returns>
    public static string CreateDosiRootFolder()
    {
        var dosiRootPath = DosiRootPath;
        
        if (!Directory.Exists(dosiRootPath))
        {
            Directory.CreateDirectory(dosiRootPath);
        }

        return dosiRootPath;
    }

    /// <summary>
    /// Gets the path to the SystemSettings.json file.
    /// </summary>
    private static string GetSettingsFilePath()
    {
        return Path.Combine(DosiRootPath, SettingsFileName);
    }

    /// <summary>
    /// Loads the system settings from SystemSettings.json file.
    /// If the file doesn't exist, creates a new default settings file.
    /// </summary>
    /// <returns>The system settings object.</returns>
    public static SystemSettings LoadSettings()
    {
        if (_currentSettings != null)
        {
            return _currentSettings;
        }

        var settingsFilePath = GetSettingsFilePath();

        if (File.Exists(settingsFilePath))
        {
            try
            {
                var jsonContent = File.ReadAllText(settingsFilePath);
                _currentSettings = JsonSerializer.Deserialize<SystemSettings>(jsonContent);
                if (_currentSettings == null)
                {
                    _currentSettings = new SystemSettings();
                }
            }
            catch
            {
                // If deserialization fails, create new default settings
                _currentSettings = new SystemSettings();
            }
        }
        else
        {
            _currentSettings = new SystemSettings();
        }

        return _currentSettings;
    }

    /// <summary>
    /// Saves the current system settings to SystemSettings.json file.
    /// </summary>
    public static void SaveSettings(SystemSettings settings)
    {
        _currentSettings = settings;
        _currentSettings.LastModifiedDate = DateTime.Now;

        var settingsFilePath = GetSettingsFilePath();
        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        var jsonContent = JsonSerializer.Serialize(_currentSettings, options);
        File.WriteAllText(settingsFilePath, jsonContent);
    }

    /// <summary>
    /// Gets the current system settings. Loads them if not already loaded.
    /// </summary>
    public static SystemSettings GetCurrentSettings()
    {
        if (_currentSettings == null)
        {
            LoadSettings();
        }

        return _currentSettings!;
    }
}