// filepath: /home/tyler/Desktop/DAX.OSI - Master Source/DOSI.Core/Applications/IDosiApplication.cs
using Avalonia.Media.Imaging;

namespace DOSI.Core.Applications;

/// <summary>
/// Interface that all DOSI applications must implement.
/// Applications are plugins that can be loaded and run within the DOSI environment.
/// </summary>
public interface IDosiApplication
{
    /// <summary>
    /// Unique identifier for the application.
    /// </summary>
    string AppId { get; }
    
    /// <summary>
    /// Display name of the application.
    /// </summary>
    string Name { get; }
    
    /// <summary>
    /// Description of what the application does.
    /// </summary>
    string Description { get; }
    
    /// <summary>
    /// Version of the application.
    /// </summary>
    Version Version { get; }
    
    /// <summary>
    /// Author/developer of the application.
    /// </summary>
    string Author { get; }
    
    /// <summary>
    /// Category of the application (e.g., "Utilities", "Games", "Productivity").
    /// </summary>
    string Category { get; }
    
    /// <summary>
    /// Icon for the application (optional).
    /// </summary>
    Bitmap? Icon { get; }
    
    /// <summary>
    /// Whether the application supports multiple instances.
    /// </summary>
    bool AllowMultipleInstances { get; }
    
    /// <summary>
    /// Called when the application is first loaded into the system.
    /// Use this for one-time initialization.
    /// </summary>
    void OnLoad();
    
    /// <summary>
    /// Called when the application is unloaded from the system.
    /// Use this for cleanup.
    /// </summary>
    void OnUnload();
    
    /// <summary>
    /// Creates and returns a new instance of the application's main window.
    /// </summary>
    IDosiApplicationInstance CreateInstance();
}

