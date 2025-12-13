// filepath: /home/tyler/Desktop/DAX.OSI - Master Source/DOSI.Core/Applications/DosiApplicationInstanceBase.cs
using DOSI.Core.Windowing;

namespace DOSI.Core.Applications;

/// <summary>
/// Base class for DOSI application instances. Provides default implementations.
/// </summary>
public abstract class DosiApplicationInstanceBase : IDosiApplicationInstance
{
    private bool _disposed;
    
    protected DosiApplicationInstanceBase(IDosiApplication application)
    {
        Application = application ?? throw new ArgumentNullException(nameof(application));
        InstanceId = Guid.NewGuid();
    }
    
    public Guid InstanceId { get; }
    public IDosiApplication Application { get; }
    public abstract DosiWindow MainWindow { get; }
    public bool IsRunning { get; private set; }
    
    public virtual void Start()
    {
        if (IsRunning) return;
        IsRunning = true;
        OnStarted();
    }
    
    public virtual void Stop()
    {
        if (!IsRunning) return;
        IsRunning = false;
        OnStopped();
    }
    
    public virtual void OnFocused()
    {
    }
    
    public virtual void OnUnfocused()
    {
    }
    
    protected virtual void OnStarted()
    {
    }
    
    protected virtual void OnStopped()
    {
    }
    
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        
        if (disposing)
        {
            Stop();
        }
        
        _disposed = true;
    }
    
    ~DosiApplicationInstanceBase()
    {
        Dispose(false);
    }
}

