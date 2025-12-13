using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using DOSI.Core.Accent;
using DOSI.Core.Applications;
using DOSI.Core.Users;
using DOSI.Core.Windowing;

namespace DAX.OSI.UI;

public class AppMenuItem
{
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = "⚙";
    public Action? LaunchAction { get; set; }
}

public class DesktopScreen : DosiScreen
{
    private TextBlock? _welcomeText;
    private Border? _taskBar;
    private TextBlock? _clockText;
    private Avalonia.Threading.DispatcherTimer? _clockTimer;
    private Border? _appsMenuButton;
    private Border? _appsMenuPopup;
    private bool _isMenuOpen;
    private readonly List<AppMenuItem> _applications = new();
    
    // Event to request opening an application window
    public event EventHandler<AppMenuItem>? ApplicationLaunchRequested;
    
    /// <summary>
    /// Gets the applications menu popup control for external positioning (e.g., in MainWindow canvas)
    /// </summary>
    public Border? AppsMenuPopup => _appsMenuPopup;
    
    public DesktopScreen()
    {
        Type = ScreenType.Desktop;
        ScreenName = "Desktop";
        
        RegisterDefaultApplications();
        BuildContent();
        StartClock();
        
        // Listen for accent changes and crossfade the background
        AccentManager.Instance.ThemeChanged += OnThemeChanged;
    }
    
    private void OnThemeChanged(object? sender, AccentChangedEventArgs e)
    {
        // Crossfade transition to the new accent background
        _ = TransitionToAccentAsync(e.Theme, 400);
    }
    
    protected override void OnScreenDeactivated()
    {
        base.OnScreenDeactivated();
        _clockTimer?.Stop();
        
        // Unsubscribe from accent changes
        AccentManager.Instance.ThemeChanged -= OnThemeChanged;
        
        // Unsubscribe from application changes
        ApplicationManager.Instance.ApplicationRegistered -= OnApplicationRegistered;
        ApplicationManager.Instance.ApplicationUnregistered -= OnApplicationUnregistered;
    }
    
    private void RegisterDefaultApplications()
    {
        _applications.Add(new AppMenuItem
        {
            Name = "Terminal",
            Icon = "⌘",
            LaunchAction = () => ApplicationLaunchRequested?.Invoke(this, _applications[0])
        });
        
        _applications.Add(new AppMenuItem
        {
            Name = "File Explorer",
            Icon = "📁",
            LaunchAction = () => ApplicationLaunchRequested?.Invoke(this, _applications[1])
        });
        
        _applications.Add(new AppMenuItem
        {
            Name = "Accent Changer",
            Icon = "🎨",
            LaunchAction = () => ApplicationLaunchRequested?.Invoke(this, _applications[2])
        });
        
        _applications.Add(new AppMenuItem
        {
            Name = "DOSI IDE",
            Icon = "💻",
            LaunchAction = () => ApplicationLaunchRequested?.Invoke(this, _applications[3])
        });
        
        // Load any user-published applications from ApplicationManager
        LoadPublishedApplications();
        
        // Subscribe to new applications being registered/unregistered
        ApplicationManager.Instance.ApplicationRegistered += OnApplicationRegistered;
        ApplicationManager.Instance.ApplicationUnregistered += OnApplicationUnregistered;
    }
    
    private void LoadPublishedApplications()
    {
        foreach (var app in ApplicationManager.Instance.GetAllApplications())
        {
            // Skip if we already have this app (e.g., default apps)
            if (_applications.Exists(a => a.Name == app.Name))
                continue;
            
            var menuItem = new AppMenuItem
            {
                Name = app.Name,
                Icon = "📦",
                LaunchAction = () => LaunchRegisteredApp(app.AppId)
            };
            _applications.Add(menuItem);
        }
    }
    
    private void OnApplicationRegistered(object? sender, ApplicationEventArgs e)
    {
        // A new application was registered - add it to the menu
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            // Check if it's already in the list
            if (_applications.Exists(a => a.Name == e.Application.Name))
                return;
            
            var menuItem = new AppMenuItem
            {
                Name = e.Application.Name,
                Icon = "📦",
                LaunchAction = () => LaunchRegisteredApp(e.Application.AppId)
            };
            _applications.Add(menuItem);
            
            // Rebuild the menu popup to include the new app
            RebuildAppsMenuPopup();
        });
    }
    
    private void OnApplicationUnregistered(object? sender, ApplicationEventArgs e)
    {
        // An application was unregistered - remove it from the menu
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            // Find and remove the app from the list (only if it's a user app, not a default app)
            var existingApp = _applications.Find(a => a.Name == e.Application.Name);
            if (existingApp != null)
            {
                // Don't remove default apps (Terminal, File Explorer, Accent Changer, DOSI IDE)
                var defaultApps = new[] { "Terminal", "File Explorer", "Accent Changer", "DOSI IDE" };
                if (!defaultApps.Contains(existingApp.Name))
                {
                    _applications.Remove(existingApp);
                    RebuildAppsMenuPopup();
                }
            }
        });
    }
    
    private void LaunchRegisteredApp(string appId)
    {
        var app = ApplicationManager.Instance.GetApplication(appId);
        if (app != null)
        {
            ApplicationManager.Instance.LaunchApplication(app);
        }
    }
    
    private void RebuildAppsMenuPopup()
    {
        if (_appsMenuPopup == null) return;
        
        // Clear and rebuild the menu
        var menuStack = _appsMenuPopup.Child as StackPanel;
        if (menuStack == null) return;
        
        menuStack.Children.Clear();
        foreach (var app in _applications)
        {
            var menuItem = CreateMenuItem(app);
            menuStack.Children.Add(menuItem);
        }
    }
    
    private void BuildContent()
    {
        // Create taskbar at the top
        _taskBar = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(180, 0, 0, 0)),
            Height = 32,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Top
        };
        
        var taskBarContent = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto")
        };
        
        // Left side - Applications Menu Button
        var leftPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        
        _appsMenuButton = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(10, 4),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        var menuButtonContent = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6
        };
        
        var menuIcon = new TextBlock
        {
            Text = "☰",
            FontSize = 14,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center
        };
        
        var menuLabel = new TextBlock
        {
            Text = "Apps",
            FontSize = 12,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center
        };
        
        menuButtonContent.Children.Add(menuIcon);
        menuButtonContent.Children.Add(menuLabel);
        _appsMenuButton.Child = menuButtonContent;
        
        // Menu button hover effects
        _appsMenuButton.PointerEntered += (_, _) =>
        {
            _appsMenuButton.Background = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255));
        };
        _appsMenuButton.PointerExited += (_, _) =>
        {
            if (!_isMenuOpen)
                _appsMenuButton.Background = Brushes.Transparent;
        };
        _appsMenuButton.PointerPressed += (_, _) => ToggleAppsMenu();
        
        leftPanel.Children.Add(_appsMenuButton);
        Grid.SetColumn(leftPanel, 0);
        
        // Center - can add window buttons later
        var centerPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(centerPanel, 1);
        
        // Right side - date and time
        var rightPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        
        _clockText = new TextBlock
        {
            Text = DateTime.Now.ToString("dddd, MMMM d, yyyy  h:mm tt"),
            FontSize = 12,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center
        };
        rightPanel.Children.Add(_clockText);
        
        Grid.SetColumn(rightPanel, 2);
        
        taskBarContent.Children.Add(leftPanel);
        taskBarContent.Children.Add(centerPanel);
        taskBarContent.Children.Add(rightPanel);
        
        _taskBar.Child = taskBarContent;
        
        // Create Applications Menu Popup
        BuildAppsMenuPopup();
        
        // Create a centered welcome message
        var container = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 20
        };
        
        _welcomeText = new TextBlock
        {
            Text = GetWelcomeMessage(),
            FontSize = 32,
            FontWeight = FontWeight.Light,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        
        var subText = new TextBlock
        {
            Text = "Press Ctrl+T to open a terminal",
            FontSize = 16,
            FontWeight = FontWeight.Light,
            Foreground = new SolidColorBrush(Color.FromArgb(180, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        
        container.Children.Add(_welcomeText);
        container.Children.Add(subText);
        
        // Add elements to content panel
        ContentPanel?.Children.Add(container);
        ContentPanel?.Children.Add(_taskBar);
        // Note: _appsMenuPopup is NOT added here - it will be added to MainWindow canvas
        // so it appears above all DosiWindows
    }
    
    private void BuildAppsMenuPopup()
    {
        _appsMenuPopup = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(240, 30, 30, 30)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(100, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6),
            IsVisible = false,
            MinWidth = 180
        };
        
        var menuStack = new StackPanel
        {
            Spacing = 2
        };
        
        foreach (var app in _applications)
        {
            var menuItem = CreateMenuItem(app);
            menuStack.Children.Add(menuItem);
        }
        
        _appsMenuPopup.Child = menuStack;
    }
    
    private Border CreateMenuItem(AppMenuItem app)
    {
        var item = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(10, 8),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10
        };
        
        var icon = new TextBlock
        {
            Text = app.Icon,
            FontSize = 16,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
            Width = 20
        };
        
        var label = new TextBlock
        {
            Text = app.Name,
            FontSize = 13,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center
        };
        
        content.Children.Add(icon);
        content.Children.Add(label);
        item.Child = content;
        
        // Hover effects
        item.PointerEntered += (_, _) =>
        {
            var accentColor = AccentManager.Instance.CurrentTheme.Primary;
            item.Background = new SolidColorBrush(Color.FromArgb(80, accentColor.R, accentColor.G, accentColor.B));
        };
        item.PointerExited += (_, _) =>
        {
            item.Background = Brushes.Transparent;
        };
        
        // Click to launch
        item.PointerPressed += (_, _) =>
        {
            CloseAppsMenu();
            app.LaunchAction?.Invoke();
        };
        
        return item;
    }
    
    private void ToggleAppsMenu()
    {
        if (_isMenuOpen)
            CloseAppsMenu();
        else
            OpenAppsMenu();
    }
    
    private void OpenAppsMenu()
    {
        if (_appsMenuPopup == null) return;
        
        _isMenuOpen = true;
        _appsMenuPopup.IsVisible = true;
        _appsMenuButton!.Background = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255));
        
        // Close menu when clicking outside
        this.PointerPressed += OnOutsideClick;
    }
    
    private void CloseAppsMenu()
    {
        if (_appsMenuPopup == null) return;
        
        _isMenuOpen = false;
        _appsMenuPopup.IsVisible = false;
        _appsMenuButton!.Background = Brushes.Transparent;
        
        this.PointerPressed -= OnOutsideClick;
    }
    
    private void OnOutsideClick(object? sender, PointerPressedEventArgs e)
    {
        var position = e.GetPosition(_appsMenuPopup);
        var menuBounds = _appsMenuPopup?.Bounds ?? default;
        
        // Check if click is outside the menu
        if (position.X < 0 || position.Y < 0 || 
            position.X > menuBounds.Width || position.Y > menuBounds.Height)
        {
            // Also check if not clicking the menu button
            var buttonPos = e.GetPosition(_appsMenuButton);
            var buttonBounds = _appsMenuButton?.Bounds ?? default;
            
            if (buttonPos.X < 0 || buttonPos.Y < 0 ||
                buttonPos.X > buttonBounds.Width || buttonPos.Y > buttonBounds.Height)
            {
                CloseAppsMenu();
            }
        }
    }
    
    private void StartClock()
    {
        _clockTimer = new Avalonia.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _clockTimer.Tick += (_, _) =>
        {
            if (_clockText != null)
            {
                _clockText.Text = DateTime.Now.ToString("dddd, MMMM d, yyyy  h:mm tt");
            }
        };
        _clockTimer.Start();
    }
    
    private static string GetWelcomeMessage()
    {
        var user = UserManager.Instance.CurrentUser;
        var greeting = GetTimeBasedGreeting();
        
        if (user != null)
        {
            return $"{greeting}, {user.Username}!";
        }
        
        return $"{greeting}!";
    }
    
    private static string GetTimeBasedGreeting()
    {
        var hour = DateTime.Now.Hour;
        
        return hour switch
        {
            >= 5 and < 12 => "Good morning",
            >= 12 and < 17 => "Good afternoon",
            >= 17 and < 21 => "Good evening",
            _ => "Good night"
        };
    }
    
    public void UpdateWelcomeMessage()
    {
        if (_welcomeText != null)
        {
            _welcomeText.Text = GetWelcomeMessage();
        }
    }
}