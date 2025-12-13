// filepath: /home/tyler/Desktop/DAX.OSI - Master Source/DOSI.Core/Applications/DosiApplicationBase.cs
using Avalonia.Media.Imaging;

namespace DOSI.Core.Applications;

/// <summary>
/// Base class for DOSI applications. Provides default implementations for common functionality.
/// Inherit from this class to create a new application.
/// </summary>
public abstract class DosiApplicationBase : IDosiApplication
{
    public abstract string AppId { get; }
    public abstract string Name { get; }
    public virtual string Description => string.Empty;
    public virtual Version Version => new(1, 0, 0);
    public virtual string Author => "Unknown";
    public virtual string Category => "Uncategorized";
    public virtual Bitmap? Icon => null;
    public virtual bool AllowMultipleInstances => true;
    
    private bool _isLoaded;
    
    public bool IsLoaded => _isLoaded;
    
    public virtual void OnLoad()
    {
        _isLoaded = true;
    }
    
    public virtual void OnUnload()
    {
        _isLoaded = false;
    }
    
    public abstract IDosiApplicationInstance CreateInstance();
    
    public override string ToString() => $"{Name} v{Version} by {Author}";
}

