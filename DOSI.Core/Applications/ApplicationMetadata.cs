// filepath: /home/tyler/Desktop/DAX.OSI - Master Source/DOSI.Core/Applications/ApplicationMetadata.cs
using System.Text.Json.Serialization;

namespace DOSI.Core.Applications;

/// <summary>
/// Metadata for a DOSI application, can be serialized to/from JSON.
/// </summary>
public class ApplicationMetadata
{
    [JsonPropertyName("appId")]
    public string AppId { get; set; } = string.Empty;
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
    
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0.0";
    
    [JsonPropertyName("author")]
    public string Author { get; set; } = "Unknown";
    
    [JsonPropertyName("category")]
    public string Category { get; set; } = "Uncategorized";
    
    [JsonPropertyName("iconPath")]
    public string? IconPath { get; set; }
    
    [JsonPropertyName("entryAssembly")]
    public string? EntryAssembly { get; set; }
    
    [JsonPropertyName("entryType")]
    public string? EntryType { get; set; }
    
    [JsonPropertyName("allowMultipleInstances")]
    public bool AllowMultipleInstances { get; set; } = true;
    
    [JsonPropertyName("minDosiVersion")]
    public string? MinDosiVersion { get; set; }
    
    [JsonPropertyName("dependencies")]
    public List<string> Dependencies { get; set; } = new();
    
    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();
    
    /// <summary>
    /// Validates the metadata.
    /// </summary>
    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(AppId) 
               && !string.IsNullOrWhiteSpace(Name);
    }
    
    public override string ToString() => $"{Name} v{Version}";
}

