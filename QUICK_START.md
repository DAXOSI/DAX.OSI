s # Quick Start Guide - DosiWindow & WindowManager

## 🎯 Overview
You now have a complete custom window management system with:
- **DosiWindow.cs**: Custom OS-like window UI with drag, resize, and controls
- **WindowManager.cs**: Singleton manager for all windows with z-order and focus handling
- **SystemConfiguration.cs**: Settings and folder management (already existed, now integrated)

---

## 🚀 Quick Start

### Creating Your First Custom Window

```csharp
// Import the windowing namespace
using DOSI.Core.Windowing;

// Create a window
var customWindow = new DosiWindow
{
    WindowTitle = "My Custom Window",
    Width = 600,
    Height = 400
};

// Add your content
var content = new StackPanel
{
    Orientation = Orientation.Vertical,
    Padding = new Thickness(20)
};

content.Children.Add(new TextBlock { Text = "Hello from custom window!" });
customWindow.Content = content;

// Register with manager (singleton)
WindowManager.Instance.RegisterWindow(customWindow, "My Custom Window");

// Display the window
// Add to your container/parent element
```

---

## 📋 Key Classes Reference

### DosiWindow
**Namespace**: `DOSI.Core.Windowing`

| Property | Type | Purpose |
|----------|------|---------|
| `WindowTitle` | `string` | Window title displayed in title bar |
| `IsMaximized` | `bool` | Current maximize state |
| `WindowId` | `Guid` | Unique window identifier |
| `TitleBarColor` | `Color` | Title bar background color |
| `BorderColor` | `Color` | Window border color |

| Method | Purpose |
|--------|---------|
| `OnWindowClosing()` | Called when close button clicked |
| `MinimizeWindow()` | Hide the window |
| `ToggleMaximize()` | Toggle max/restore state |

### WindowManager
**Namespace**: `DOSI.Core.Windowing`

| Property | Purpose |
|----------|---------|
| `Instance` | Get singleton instance |
| `Windows` | Get all managed windows |
| `FocusedWindow` | Get currently focused window |

| Method | Purpose |
|--------|---------|
| `RegisterWindow(window, title)` | Add window to manager |
| `UnregisterWindow(windowId)` | Remove window from manager |
| `SetFocus(windowId)` | Focus a specific window |
| `BringToFront(windowId)` | Move window to top |
| `SendToBack(windowId)` | Move window to bottom |
| `Minimize(windowId)` | Minimize a window |
| `Restore(windowId)` | Restore minimized window |
| `GetWindow(windowId)` | Get window by ID |
| `GetWindowByTitle(title)` | Get window by title |
| `GetVisibleWindows()` | Get all visible windows in z-order |
| `CloseAll()` | Close all windows |

---

## 🎨 Customizing Window Appearance

```csharp
var window = new DosiWindow
{
    WindowTitle = "Styled Window",
    TitleBarColor = Color.Parse("#2196F3"),      // Blue title bar
    BorderColor = Color.Parse("#1565C0"),        // Dark blue border
    Width = 800,
    Height = 600
};

WindowManager.Instance.RegisterWindow(window);
```

**Predefined Colors** (adjust hex values as needed):
- `#3C3C3C` - Dark Gray (default title bar)
- `#2D2D2D` - Darker Gray (default border)
- `#505050` - Light Gray (button hover)

---

## 📌 Window Events

```csharp
// Handle window closing
window.Closing += (s, e) =>
{
    Console.WriteLine("Window closing!");
};

// Subscribe to manager events
WindowManager.Instance.WindowRegistered += (s, e) =>
{
    Console.WriteLine($"Window {e.WindowInfo.Title} registered");
};

WindowManager.Instance.FocusChanged += (s, e) =>
{
    Console.WriteLine($"Focus changed to {e.WindowInfo.Title}");
};

WindowManager.Instance.ZOrderChanged += (s, e) =>
{
    Console.WriteLine($"Z-order changed for {e.WindowInfo.Title}");
};
```

---

## ⌨️ User Interactions

### Title Bar
- **Click & Drag**: Move window
- **Double-Click**: Maximize/Restore
- **Minimize Button (−)**: Hide window
- **Maximize Button (□)**: Toggle maximize
- **Close Button (✕)**: Close window

### Window Edges
- **Drag any edge**: Resize window (8 directions)
- **Cursor changes** based on position (visual feedback)
- **Minimum size**: 200x150 pixels (enforced)

---

## 📂 Settings & Folder Structure

### Automatic Folder Creation
On app startup, the `DOSI` folder is created in the output directory:
```
<OutputDirectory>/
├── DOSI/
│   └── SystemSettings.json
└── [other app files]
```

### Settings File Format
```json
{
  "appName": "DAX.OSI",
  "version": "1.0.0",
  "createdDate": "2024-12-09T...",
  "lastModifiedDate": "2024-12-09T...",
  "debugMode": false
}
```

### Working with Settings

```csharp
using DOSI.Core.System;

// Load settings
var settings = SystemConfiguration.LoadSettings();

// Modify
settings.DebugMode = true;
settings.Version = "1.1.0";

// Save
SystemConfiguration.SaveSettings(settings);

// Get current (cached)
var current = SystemConfiguration.GetCurrentSettings();

// Get folder path
var dosiPath = SystemConfiguration.DosiRootPath;
```

---

## 🔧 Common Tasks

### Create Multiple Windows

```csharp
for (int i = 1; i <= 3; i++)
{
    var window = new DosiWindow
    {
        WindowTitle = $"Window {i}",
        Width = 400,
        Height = 300
    };
    
    WindowManager.Instance.RegisterWindow(window);
}
```

### Query Windows

```csharp
// Get all windows
var allWindows = WindowManager.Instance.Windows;

// Get visible only
var visible = WindowManager.Instance.GetVisibleWindows();

// Get specific window
var window = WindowManager.Instance.GetWindow(windowId);

// Count windows
int total = WindowManager.Instance.GetWindowCount();
int minimized = WindowManager.Instance.GetMinimizedWindowCount();
```

### Window Focus Flow

```csharp
// When user clicks a window
WindowManager.Instance.SetFocus(clickedWindowId);

// Automatically brings to front AND sets focus
// Old focused window loses focus
```

### Close All Windows

```csharp
WindowManager.Instance.CloseAll();
```

---

## 🛠️ Integration Points

### In Your MainWindow or Container:

```csharp
public class MainWindow : Window
{
    public MainWindow()
    {
        // Your window setup...
        
        // Create a canvas for windows
        var windowContainer = new Canvas();
        
        // Create custom window
        var window = new DosiWindow
        {
            WindowTitle = "Child Window",
            Width = 400,
            Height = 300
        };
        
        // Register it
        WindowManager.Instance.RegisterWindow(window);
        
        // Add to canvas
        windowContainer.Children.Add(window);
        Canvas.SetLeft(window, 100);
        Canvas.SetTop(window, 100);
        
        Content = windowContainer;
    }
}
```

---

## ⚠️ Important Notes

1. **Singleton Pattern**: WindowManager is a singleton. Access via `WindowManager.Instance`
2. **Thread Safety**: Safe for multi-threaded environments (list is thread-safe)
3. **Event Cleanup**: Subscribe to close events to clean up resources
4. **Window ID**: Each window gets a unique GUID automatically
5. **Z-Order**: Counter-based, increases monotonically (no overflow risk in normal use)

---

## 📊 Window Information

Each managed window has metadata available:

```csharp
var windowInfo = WindowManager.Instance.GetWindow(windowId);
if (windowInfo != null)
{
    Console.WriteLine($"Title: {windowInfo.Title}");
    Console.WriteLine($"Z-Order: {windowInfo.ZOrder}");
    Console.WriteLine($"Is Minimized: {windowInfo.IsMinimized}");
    Console.WriteLine($"Is Maximized: {windowInfo.IsMaximized}");
    Console.WriteLine($"Created: {windowInfo.CreatedTime}");
}
```

---

## 🎓 Example Application

See `IMPLEMENTATION_SUMMARY.md` for comprehensive documentation and architecture overview.

---

**Status**: ✅ Ready to use - All files compile successfully!

