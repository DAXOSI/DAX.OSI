// Example: Full Integration of DosiWindow and WindowManager
// This shows how to use the custom window system in your application

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DOSI.Core.Windowing;
using DOSI.Core.System;

namespace DAX.OSI.Examples;

/// <summary>
/// Example demonstrating the full capabilities of DosiWindow and WindowManager
/// </summary>
public class WindowSystemExample
{
    // Example 1: Create and manage a custom window
    public void Example_CreateCustomWindow()
    {
        // Create a new DosiWindow
        var window = new DosiWindow
        {
            WindowTitle = "Example Custom Window",
            Width = 600,
            Height = 400
        };

        // Create content for the window
        var contentPanel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Padding = new Thickness(20),
            Spacing = 10
        };

        contentPanel.Children.Add(new TextBlock
        {
            Text = "Welcome to Custom Window!",
            FontSize = 16,
            FontWeight = FontWeight.Bold
        });

        contentPanel.Children.Add(new TextBlock
        {
            Text = $"Window ID: {window.WindowId}",
            FontSize = 12
        });

        // Set the content
        window.Content = contentPanel;

        // Register with the window manager
        WindowManager.Instance.RegisterWindow(window, "Example Window");
    }

    // Example 2: Multiple window management
    public void Example_MultipleWindows()
    {
        // Create 3 windows
        for (int i = 1; i <= 3; i++)
        {
            var window = new DosiWindow
            {
                WindowTitle = $"Window {i}",
                Width = 400 + (i * 50),
                Height = 300 + (i * 50)
            };

            // Add simple content
            var content = new TextBlock
            {
                Text = $"This is window number {i}",
                Margin = new Thickness(20)
            };
            window.Content = content;

            // Register with manager
            WindowManager.Instance.RegisterWindow(window, $"Window {i}");
        }

        // All windows now managed by WindowManager.Instance
    }

    // Example 3: Z-order and focus management
    public void Example_WindowFocus()
    {
        // Get all windows
        var windows = WindowManager.Instance.Windows;

        if (windows.Count > 0)
        {
            // Bring first window to front
            WindowManager.Instance.BringToFront(windows[0].WindowId);

            // Set focus to it
            WindowManager.Instance.SetFocus(windows[0].WindowId);

            // Send another to back
            if (windows.Count > 1)
            {
                WindowManager.Instance.SendToBack(windows[1].WindowId);
            }
        }

        // Get currently focused window
        var focused = WindowManager.Instance.FocusedWindow;
        if (focused != null)
        {
            System.Console.WriteLine($"Focused window: {focused.Title}");
        }
    }

    // Example 4: Window queries
    public void Example_QueryWindows()
    {
        // Get all windows
        var allWindows = WindowManager.Instance.Windows;
        System.Console.WriteLine($"Total windows: {allWindows.Count}");

        // Get visible windows (not minimized)
        var visible = WindowManager.Instance.GetVisibleWindows();
        System.Console.WriteLine($"Visible windows: {visible.Count()}");

        // Get window by ID
        if (allWindows.Count > 0)
        {
            var windowId = allWindows[0].WindowId;
            var window = WindowManager.Instance.GetWindow(windowId);
            if (window != null)
            {
                System.Console.WriteLine($"Found window: {window.Title}");
            }
        }

        // Get window by title
        var titleWindow = WindowManager.Instance.GetWindowByTitle("Example Window");
        if (titleWindow != null)
        {
            System.Console.WriteLine($"Found by title: {titleWindow.Title}");
        }

        // Count minimized windows
        int minimizedCount = WindowManager.Instance.GetMinimizedWindowCount();
        System.Console.WriteLine($"Minimized windows: {minimizedCount}");
    }

    // Example 5: Window minimize/restore
    public void Example_MinimizeRestore()
    {
        var windows = WindowManager.Instance.Windows;

        if (windows.Count > 0)
        {
            var windowId = windows[0].WindowId;

            // Minimize window
            WindowManager.Instance.Minimize(windowId);
            System.Console.WriteLine("Window minimized");

            // Later: Restore window
            WindowManager.Instance.Restore(windowId);
            System.Console.WriteLine("Window restored");

            // Toggle minimize
            WindowManager.Instance.ToggleMinimize(windowId);
        }
    }

    // Example 6: Window events
    public void Example_WindowEvents()
    {
        var window = new DosiWindow
        {
            WindowTitle = "Event Example"
        };

        // Subscribe to window closing event
        window.Closing += (sender, args) =>
        {
            System.Console.WriteLine("Window is closing!");
        };

        // Subscribe to manager events
        WindowManager.Instance.WindowRegistered += (sender, args) =>
        {
            System.Console.WriteLine($"Window registered: {args.WindowInfo.Title}");
        };

        WindowManager.Instance.WindowUnregistered += (sender, args) =>
        {
            System.Console.WriteLine($"Window unregistered: {args.WindowInfo.Title}");
        };

        WindowManager.Instance.FocusChanged += (sender, args) =>
        {
            System.Console.WriteLine($"Focus changed to: {args.WindowInfo.Title}");
        };

        WindowManager.Instance.ZOrderChanged += (sender, args) =>
        {
            System.Console.WriteLine($"Z-order changed for: {args.WindowInfo.Title}");
        };

        WindowManager.Instance.RegisterWindow(window);
    }

    // Example 7: Custom styling
    public void Example_CustomStyling()
    {
        var window = new DosiWindow
        {
            WindowTitle = "Styled Window",
            TitleBarColor = Color.Parse("#2196F3"),  // Blue
            BorderColor = Color.Parse("#1565C0"),    // Dark blue
            Width = 500,
            Height = 400
        };

        // Add styled content
        var panel = new StackPanel
        {
            Background = Brushes.White,
            Padding = new Thickness(20)
        };

        panel.Children.Add(new TextBlock
        {
            Text = "Custom Styled Window",
            Foreground = Brushes.Black,
            FontSize = 14
        });

        window.Content = panel;
        WindowManager.Instance.RegisterWindow(window);
    }

    // Example 8: Settings integration
    public void Example_SettingsIntegration()
    {
        // Load application settings
        var settings = SystemConfiguration.LoadSettings();

        System.Console.WriteLine($"App Name: {settings.AppName}");
        System.Console.WriteLine($"Version: {settings.Version}");
        System.Console.WriteLine($"Debug Mode: {settings.DebugMode}");

        // Modify settings
        settings.DebugMode = true;

        // Save changes
        SystemConfiguration.SaveSettings(settings);

        // Settings are automatically saved to:
        // <OutputDirectory>/DOSI/SystemSettings.json

        // Get the DOSI folder path
        string dosiPath = SystemConfiguration.DosiRootPath;
        System.Console.WriteLine($"DOSI Folder: {dosiPath}");
    }

    // Example 9: Complex window hierarchy
    public void Example_WindowHierarchy()
    {
        // Create a parent window
        var parentWindow = new DosiWindow
        {
            WindowTitle = "Parent Window",
            Width = 600,
            Height = 500
        };

        // Create content with buttons to spawn child windows
        var buttonPanel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Padding = new Thickness(20),
            Spacing = 10
        };

        var spawnButton = new Button
        {
            Content = "Spawn Child Window"
        };

        int childCount = 0;
        spawnButton.Click += (s, e) =>
        {
            childCount++;
            var child = new DosiWindow
            {
                WindowTitle = $"Child Window {childCount}",
                Width = 300,
                Height = 200
            };

            child.Content = new TextBlock
            {
                Text = $"Child {childCount}",
                Margin = new Thickness(20)
            };

            WindowManager.Instance.RegisterWindow(child);
        };

        buttonPanel.Children.Add(spawnButton);
        parentWindow.Content = buttonPanel;

        WindowManager.Instance.RegisterWindow(parentWindow, "Parent");
    }

    // Example 10: Cleanup and close all
    public void Example_CloseAll()
    {
        // Get count before closing
        int windowCount = WindowManager.Instance.GetWindowCount();
        System.Console.WriteLine($"Closing {windowCount} windows...");

        // Close all windows
        WindowManager.Instance.CloseAll();

        System.Console.WriteLine($"All windows closed. Count: {WindowManager.Instance.GetWindowCount()}");
    }

    // Example 11: Window state inspection
    public void Example_InspectWindowState()
    {
        var windows = WindowManager.Instance.Windows;

        foreach (var windowInfo in windows)
        {
            System.Console.WriteLine("=== Window Info ===");
            System.Console.WriteLine($"ID: {windowInfo.WindowId}");
            System.Console.WriteLine($"Title: {windowInfo.Title}");
            System.Console.WriteLine($"Z-Order: {windowInfo.ZOrder}");
            System.Console.WriteLine($"Is Minimized: {windowInfo.IsMinimized}");
            System.Console.WriteLine($"Is Maximized: {windowInfo.IsMaximized}");
            System.Console.WriteLine($"Created: {windowInfo.CreatedTime}");
            System.Console.WriteLine();
        }

        // Show focused window
        if (WindowManager.Instance.FocusedWindow is var focused && focused != null)
        {
            System.Console.WriteLine($"Currently Focused: {focused.Title}");
        }
    }

    // Example 12: Window lifecycle
    public void Example_WindowLifecycle()
    {
        var window = new DosiWindow
        {
            WindowTitle = "Lifecycle Example"
        };

        // Stage 1: Create
        System.Console.WriteLine("1. Created window");

        // Stage 2: Configure
        window.Width = 400;
        window.Height = 300;
        System.Console.WriteLine("2. Configured window");

        // Stage 3: Register
        WindowManager.Instance.RegisterWindow(window);
        System.Console.WriteLine($"3. Registered window (ID: {window.WindowId})");

        // Stage 4: Interact
        WindowManager.Instance.SetFocus(window.WindowId);
        System.Console.WriteLine("4. Set focus");

        WindowManager.Instance.BringToFront(window.WindowId);
        System.Console.WriteLine("5. Brought to front");

        // Stage 5: Minimize
        WindowManager.Instance.Minimize(window.WindowId);
        System.Console.WriteLine("6. Minimized");

        // Stage 6: Restore
        WindowManager.Instance.Restore(window.WindowId);
        System.Console.WriteLine("7. Restored");

        // Stage 7: Close
        window.OnWindowClosing();
        System.Console.WriteLine("8. Closed");
    }
}

/// <summary>
/// How to use in your main application:
/// 
/// 1. In App.cs, settings are automatically initialized:
///    - DOSI folder is created
///    - SystemSettings.json is created if it doesn't exist
/// 
/// 2. In your MainWindow or container:
///    var window = new DosiWindow { ... };
///    WindowManager.Instance.RegisterWindow(window);
///    // Add window to your container
/// 
/// 3. Access WindowManager anywhere:
///    var focused = WindowManager.Instance.FocusedWindow;
///    var windows = WindowManager.Instance.GetVisibleWindows();
/// 
/// 4. Settings are available globally:
///    var settings = SystemConfiguration.GetCurrentSettings();
/// </summary>

