// filepath: /home/tyler/Desktop/DAX.OSI - Master Source/DOSI.Core/Applications/ApplicationAttribute.cs
namespace DOSI.Core.Applications;

/// <summary>
/// Attribute to mark a class as a DOSI application with metadata.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public class DosiApplicationAttribute : Attribute
{
    public DosiApplicationAttribute(string appId, string name)
    {
        AppId = appId ?? throw new ArgumentNullException(nameof(appId));
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }
    
    public string AppId { get; }
    public string Name { get; }
    public string Description { get; set; } = string.Empty;
    public string Author { get; set; } = "Unknown";
    public string Category { get; set; } = "Uncategorized";
    public string Version { get; set; } = "1.0.0";
    public bool AllowMultipleInstances { get; set; } = true;
    
    public override string ToString() => $"{Name} ({AppId}) v{Version}";
}

/// <summary>
/// Attribute to mark a command handler method for terminal integration.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
public class DosiCommandAttribute : Attribute
{
    public DosiCommandAttribute(string name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }
    
    public string Name { get; }
    public string Description { get; set; } = string.Empty;
    
    public override string ToString() => $"Command: {Name}";
}

