using Avalonia.Controls;

namespace DOSI.Core.Windowing;

/// <summary>
/// Manages all DosiWindow instances, handling z-ordering, focus, and window lifecycle.
/// </summary>
public class WindowManager
{
    private static WindowManager? _instance;
    private readonly List<WindowInfo> _windows = new();
    private WindowInfo? _focusedWindow;
    private int _zOrderCounter;
    
    /// <summary>
    /// Gets the singleton instance of the WindowManager.
    /// </summary>
    public static WindowManager Instance
    {
        get
        {
            _instance ??= new WindowManager();
            return _instance;
        }
    }

    /// <summary>
    /// Gets all managed windows.
    /// </summary>
    public IReadOnlyList<WindowInfo> Windows => _windows.AsReadOnly();

    /// <summary>
    /// Gets the currently focused window.
    /// </summary>
    public WindowInfo? FocusedWindow => _focusedWindow;

    /// <summary>
    /// Event raised when a window is registered.
    /// </summary>
    public event EventHandler<WindowEventArgs>? WindowRegistered;

    /// <summary>
    /// Event raised when a window is unregistered/closed.
    /// </summary>
    public event EventHandler<WindowEventArgs>? WindowUnregistered;

    /// <summary>
    /// Event raised when focus changes.
    /// </summary>
    public event EventHandler<WindowEventArgs>? FocusChanged;

    /// <summary>
    /// Event raised when z-order changes.
    /// </summary>
    public event EventHandler<WindowEventArgs>? ZOrderChanged;

    private WindowManager()
    {
    }

    /// <summary>
    /// Registers a new window with the manager.
    /// </summary>
    public void RegisterWindow(DosiWindow window, string? title = null)
    {
        if (_windows.Any(w => w.WindowId == window.WindowId))
        {
            return; // Already registered
        }

        var windowInfo = new WindowInfo
        {
            WindowId = window.WindowId,
            Window = window,
            Title = title ?? window.WindowTitle,
            ZOrder = ++_zOrderCounter,
            IsMinimized = false,
            IsMaximized = false,
            CreatedTime = DateTime.Now
        };

        _windows.Add(windowInfo);

        // Subscribe to window events
        window.Closing += (_, _) => UnregisterWindow(window.WindowId);

        // Bring to front and set focus automatically when registered
        SetFocus(window.WindowId);

        OnWindowRegistered(windowInfo);
    }

    /// <summary>
    /// Unregisters a window from the manager.
    /// </summary>
    public void UnregisterWindow(Guid windowId)
    {
        var windowInfo = _windows.FirstOrDefault(w => w.WindowId == windowId);
        if (windowInfo == null)
        {
            return;
        }

        _windows.Remove(windowInfo);

        // If this was the focused window, move focus to the next window
        if (_focusedWindow?.WindowId == windowId)
        {
            var nextWindow = _windows.OrderByDescending(w => w.ZOrder).FirstOrDefault();
            if (nextWindow != null)
            {
                SetFocus(nextWindow.WindowId);
            }
            else
            {
                _focusedWindow = null;
            }
        }

        OnWindowUnregistered(windowInfo);
    }

    /// <summary>
    /// Sets focus to a specific window.
    /// </summary>
    public void SetFocus(Guid windowId)
    {
        var windowInfo = _windows.FirstOrDefault(w => w.WindowId == windowId);
        if (windowInfo == null)
        {
            return;
        }

        _focusedWindow = windowInfo;

        // Bring to front when focused
        BringToFront(windowId);

        OnFocusChanged(windowInfo);
    }

    /// <summary>
    /// Brings a window to the front (highest z-order).
    /// </summary>
    public void BringToFront(Guid windowId)
    {
        var windowInfo = _windows.FirstOrDefault(w => w.WindowId == windowId);
        if (windowInfo == null)
        {
            return;
        }

        windowInfo.ZOrder = ++_zOrderCounter;

        // Reorder in Canvas if applicable
        if (windowInfo.Window.Parent is Canvas canvas)
        {
            canvas.Children.Remove(windowInfo.Window);
            canvas.Children.Add(windowInfo.Window);
        }

        OnZOrderChanged(windowInfo);
    }

    /// <summary>
    /// Sends a window to the back (lowest z-order).
    /// </summary>
    public void SendToBack(Guid windowId)
    {
        var windowInfo = _windows.FirstOrDefault(w => w.WindowId == windowId);
        if (windowInfo == null)
        {
            return;
        }

        // Find minimum z-order and assign one below it
        var minZOrder = _windows.Min(w => w.ZOrder);
        windowInfo.ZOrder = minZOrder - 1;

        // Reorder in Canvas if applicable
        if (windowInfo.Window.Parent is Canvas canvas)
        {
            canvas.Children.Remove(windowInfo.Window);
            canvas.Children.Insert(0, windowInfo.Window);
        }

        OnZOrderChanged(windowInfo);
    }

    /// <summary>
    /// Gets a window by its ID.
    /// </summary>
    public WindowInfo? GetWindow(Guid windowId)
    {
        return _windows.FirstOrDefault(w => w.WindowId == windowId);
    }

    /// <summary>
    /// Gets a window by its title.
    /// </summary>
    public WindowInfo? GetWindowByTitle(string title)
    {
        return _windows.FirstOrDefault(w => w.Title == title);
    }

    /// <summary>
    /// Gets all windows ordered by z-order (back to front).
    /// </summary>
    public IEnumerable<WindowInfo> GetWindowsByZOrder()
    {
        return _windows.OrderBy(w => w.ZOrder);
    }

    /// <summary>
    /// Gets all windows ordered by z-order (front to back).
    /// </summary>
    public IEnumerable<WindowInfo> GetWindowsByZOrderReverse()
    {
        return _windows.OrderByDescending(w => w.ZOrder);
    }

    /// <summary>
    /// Toggles the minimized state of a window.
    /// </summary>
    public void ToggleMinimize(Guid windowId)
    {
        var windowInfo = _windows.FirstOrDefault(w => w.WindowId == windowId);
        if (windowInfo == null)
        {
            return;
        }

        windowInfo.IsMinimized = !windowInfo.IsMinimized;
        windowInfo.Window.IsVisible = !windowInfo.IsMinimized;
    }

    /// <summary>
    /// Minimizes a window.
    /// </summary>
    public void Minimize(Guid windowId)
    {
        var windowInfo = _windows.FirstOrDefault(w => w.WindowId == windowId);
        if (windowInfo == null)
        {
            return;
        }

        windowInfo.IsMinimized = true;
        windowInfo.Window.IsVisible = false;
    }

    /// <summary>
    /// Restores a minimized window.
    /// </summary>
    public void Restore(Guid windowId)
    {
        var windowInfo = _windows.FirstOrDefault(w => w.WindowId == windowId);
        if (windowInfo == null)
        {
            return;
        }

        windowInfo.IsMinimized = false;
        windowInfo.Window.IsVisible = true;
        BringToFront(windowId);
        SetFocus(windowId);
    }

    /// <summary>
    /// Gets the count of open windows.
    /// </summary>
    public int GetWindowCount()
    {
        return _windows.Count;
    }

    /// <summary>
    /// Gets the count of minimized windows.
    /// </summary>
    public int GetMinimizedWindowCount()
    {
        return _windows.Count(w => w.IsMinimized);
    }

    /// <summary>
    /// Closes all windows.
    /// </summary>
    public void CloseAll()
    {
        var windowsToClose = _windows.ToList();
        foreach (var windowInfo in windowsToClose)
        {
            windowInfo.Window.OnWindowClosing();
        }
    }

    /// <summary>
    /// Gets windows that are currently visible and not minimized.
    /// </summary>
    public IEnumerable<WindowInfo> GetVisibleWindows()
    {
        return _windows.Where(w => w.Window.IsVisible && !w.IsMinimized).OrderByDescending(w => w.ZOrder);
    }

    protected virtual void OnWindowRegistered(WindowInfo windowInfo)
    {
        WindowRegistered?.Invoke(this, new WindowEventArgs(windowInfo));
    }

    protected virtual void OnWindowUnregistered(WindowInfo windowInfo)
    {
        WindowUnregistered?.Invoke(this, new WindowEventArgs(windowInfo));
    }

    protected virtual void OnFocusChanged(WindowInfo windowInfo)
    {
        FocusChanged?.Invoke(this, new WindowEventArgs(windowInfo));
    }

    protected virtual void OnZOrderChanged(WindowInfo windowInfo)
    {
        ZOrderChanged?.Invoke(this, new WindowEventArgs(windowInfo));
    }
}

/// <summary>
/// Represents information about a managed window.
/// </summary>
public class WindowInfo
{
    private bool _isMaximized;
    private DateTime _createdTime;

    /// <summary>
    /// Gets or sets the unique identifier for this window.
    /// </summary>
    public Guid WindowId { get; set; }

    /// <summary>
    /// Gets or sets the reference to the DosiWindow instance.
    /// </summary>
    public required DosiWindow Window { get; set; }

    /// <summary>
    /// Gets or sets the window title.
    /// </summary>
    public required string Title { get; set; }

    /// <summary>
    /// Gets or sets the z-order (stacking order) of the window.
    /// Higher values mean the window is in front.
    /// </summary>
    public int ZOrder { get; set; }

    /// <summary>
    /// Gets or sets whether the window is minimized.
    /// </summary>
    public bool IsMinimized { get; set; }

    /// <summary>
    /// Gets or sets whether the window is maximized.
    /// </summary>
    public bool IsMaximized
    {
        get => _isMaximized;
        init => _isMaximized = value;
    }

    /// <summary>
    /// Gets or sets the time the window was created.
    /// </summary>
    public DateTime CreatedTime
    {
        get => _createdTime;
        init => _createdTime = value;
    }
}

/// <summary>
/// Event arguments for window manager events.
/// </summary>
public class WindowEventArgs : EventArgs
{
    private WindowInfo _windowInfo;

    public WindowEventArgs(WindowInfo windowInfo)
    {
        _windowInfo = windowInfo;
    }

    /// <summary>
    /// Gets the window information associated with this event.
    /// </summary>
    public WindowInfo WindowInfo
    {
        get => _windowInfo;
        init => _windowInfo = value;
    }
}
