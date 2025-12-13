// filepath: /home/tyler/Desktop/DAX.OSI - Master Source/DOSI.Core/Applications/IDosiApplicationInstance.cs
using DOSI.Core.Windowing;

namespace DOSI.Core.Applications;

/// <summary>
/// Represents a running instance of a DOSI application.
/// </summary>
public interface IDosiApplicationInstance : IDisposable
{
    /// <summary>
    /// Unique identifier for this instance.
    /// </summary>
    Guid InstanceId { get; }
    
    /// <summary>
    /// Reference to the parent application.
    /// </summary>
    IDosiApplication Application { get; }
    
    /// <summary>
    /// The main window for this application instance.
    /// </summary>
    DosiWindow MainWindow { get; }
    
    /// <summary>
    /// Whether this instance is currently running.
    /// </summary>
    bool IsRunning { get; }
    
    /// <summary>
    /// Called when the instance is started.
    /// </summary>
    void Start();
    
    /// <summary>
    /// Called when the instance should be stopped.
    /// </summary>
    void Stop();
    
    /// <summary>
    /// Called when the instance's window gains focus.
    /// </summary>
    void OnFocused();
    
    /// <summary>
    /// Called when the instance's window loses focus.
    /// </summary>
    void OnUnfocused();
}

