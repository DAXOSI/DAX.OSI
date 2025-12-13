using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using DAX.OSI.DefaultApplications;
using DAX.OSI.DefaultApplications.DOSIIDE;
using DAX.OSI.UI;
using DOSI.Core.Accent;
using DOSI.Core.Terminal;
using DOSI.Core.Windowing;

namespace DAX.OSI;

public class MainWindow : Window
{
    private Canvas? _windowCanvas;
    private BootScreen? _bootScreen;
    private LoginScreen? _loginScreen;
    private DesktopScreen? _desktopScreen;
    
    public MainWindow()
    {
        Title = "DAX.OSI";
        Width = 1200;
        Height = 800;

        // Create main canvas to host all windows
        _windowCanvas = new Canvas
        {
            Background = CreateAccentGradientBackground(),
            ClipToBounds = false
        };
        
        // Set the window canvas for ApplicationManager so launched apps appear on screen
        DOSI.Core.Applications.ApplicationManager.Instance.SetWindowCanvas(_windowCanvas);

        // Create and add boot screen first (so it's behind all windows)
        _bootScreen = new BootScreen();
        _windowCanvas.Children.Add(_bootScreen);
        Canvas.SetLeft(_bootScreen, 0);
        Canvas.SetTop(_bootScreen, 0);
        // Make boot screen fill the canvas
        _bootScreen.Width = Width;
        _bootScreen.Height = Height;
        _bootScreen.Activate();

        // Create login screen (starts hidden with 0 opacity)
        _loginScreen = new LoginScreen();
        _loginScreen.Opacity = 0;
        _loginScreen.Width = Width;
        _loginScreen.Height = Height;
        _windowCanvas.Children.Add(_loginScreen);
        Canvas.SetLeft(_loginScreen, 0);
        Canvas.SetTop(_loginScreen, 0);
        _loginScreen.Activate();
        
        // Subscribe to login success
        _loginScreen.LoginSuccessful += OnLoginSuccessful;
        
        // Create desktop screen (starts hidden with 0 opacity and not hit-testable)
        _desktopScreen = new DesktopScreen();
        _desktopScreen.Opacity = 0;
        _desktopScreen.IsHitTestVisible = false;
        _desktopScreen.Width = Width;
        _desktopScreen.Height = Height;
        _windowCanvas.Children.Add(_desktopScreen);
        Canvas.SetLeft(_desktopScreen, 0);
        Canvas.SetTop(_desktopScreen, 0);
        
        // Add the apps menu popup to the main canvas with high ZIndex so it appears above all DosiWindows
        if (_desktopScreen.AppsMenuPopup != null)
        {
            _windowCanvas.Children.Add(_desktopScreen.AppsMenuPopup);
            Canvas.SetLeft(_desktopScreen.AppsMenuPopup, 6);
            Canvas.SetTop(_desktopScreen.AppsMenuPopup, 38);
            _desktopScreen.AppsMenuPopup.ZIndex = 10000;
        }
        
        // Subscribe to application launch requests
        _desktopScreen.ApplicationLaunchRequested += OnApplicationLaunchRequested;

        // Start crossfade transition after 3 seconds
        StartBootToLoginTransition();

        Content = _windowCanvas;
        
        // Ensure the topmost window has proper focus after startup
        this.Opened += (_, _) =>
        {
            // Focus the last registered window (which should be on top)
            var focusedWindow = WindowManager.Instance.FocusedWindow;
            if (focusedWindow != null)
            {
                focusedWindow.Window.Focus();
            }
        };
        
        // Listen for theme changes to update background
        AccentManager.Instance.ThemeChanged += (_, _) =>
        {
            if (_windowCanvas != null)
            {
                _windowCanvas.Background = CreateAccentGradientBackground();
            }
        };
        
        // Handle window resize to update screen sizes
        this.PropertyChanged += (_, e) =>
        {
            if (e.Property == BoundsProperty)
            {
                if (_bootScreen != null)
                {
                    _bootScreen.Width = Bounds.Width;
                    _bootScreen.Height = Bounds.Height;
                }
                if (_loginScreen != null)
                {
                    _loginScreen.Width = Bounds.Width;
                    _loginScreen.Height = Bounds.Height;
                }
                if (_desktopScreen != null)
                {
                    _desktopScreen.Width = Bounds.Width;
                    _desktopScreen.Height = Bounds.Height;
                }
            }
        };
        
        // Handle keyboard shortcuts
        this.KeyDown += OnMainWindowKeyDown;
        
        // Handle window open requests from terminal commands
        TerminalManager.Instance.OpenWindowRequested += OnOpenWindowRequested;
    }
    
    private void OnOpenWindowRequested(object? sender, OpenWindowRequestEventArgs e)
    {
        if (_windowCanvas == null) return;
        
        switch (e.WindowType)
        {
            case "AccentChanger":
                OpenAccentChanger();
                break;
            case "DosiIde":
                OpenDosiIde();
                break;
        }
    }
    
    private void OpenAccentChanger()
    {
        if (_windowCanvas == null) return;
        
        var accentChanger = new AccentChanger();
        _windowCanvas.Children.Add(accentChanger);
        
        // Center the window
        var left = (Bounds.Width - accentChanger.Width) / 2;
        var top = (Bounds.Height - accentChanger.Height) / 2;
        Canvas.SetLeft(accentChanger, left);
        Canvas.SetTop(accentChanger, top);
    }
    
    private void OpenDosiIde()
    {
        if (_windowCanvas == null) return;
        
        var ide = new DosiIde();
        _windowCanvas.Children.Add(ide);
        
        // Center the window
        var left = (Bounds.Width - ide.Width) / 2;
        var top = (Bounds.Height - ide.Height) / 2;
        Canvas.SetLeft(ide, Math.Max(50, left));
        Canvas.SetTop(ide, Math.Max(50, top));
    }
    
    private void OpenDosiIdeWithProject(string csprojPath)
    {
        if (_windowCanvas == null) return;
        
        var ide = new DosiIde();
        _windowCanvas.Children.Add(ide);
        
        // Center the window
        var left = (Bounds.Width - ide.Width) / 2;
        var top = (Bounds.Height - ide.Height) / 2;
        Canvas.SetLeft(ide, Math.Max(50, left));
        Canvas.SetTop(ide, Math.Max(50, top));
        
        // Load the project after the IDE is added to the visual tree
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            ide.LoadProjectFromCsproj(csprojPath);
        });
    }
    
    private void OpenFileExplorer()
    {
        if (_windowCanvas == null) return;
        
        var explorer = new FileExplorer();
        
        // Subscribe to project open requests
        explorer.OpenProjectRequested += (_, e) =>
        {
            OpenDosiIdeWithProject(e.ProjectPath);
        };
        
        _windowCanvas.Children.Add(explorer);
        
        // Center the window
        var left = (Bounds.Width - explorer.Width) / 2;
        var top = (Bounds.Height - explorer.Height) / 2;
        Canvas.SetLeft(explorer, Math.Max(50, left));
        Canvas.SetTop(explorer, Math.Max(50, top));
    }
    
    private void OnApplicationLaunchRequested(object? sender, AppMenuItem app)
    {
        if (_windowCanvas == null) return;
        
        switch (app.Name)
        {
            case "Terminal":
                OpenNewTerminal();
                break;
            case "File Explorer":
                OpenFileExplorer();
                break;
            case "Accent Changer":
                OpenAccentChanger();
                break;
            case "DOSI IDE":
                OpenDosiIde();
                break;
        }
    }
    
    private async void OnLoginSuccessful(object? sender, DOSI.Core.Users.User user)
    {
        if (_loginScreen == null || _desktopScreen == null) return;
        
        // Ensure the accent is set to the user's profile accent
        var userTheme = AccentManager.Instance.GetTheme(user.ProfileAccent);
        if (userTheme != null)
        {
            AccentManager.Instance.SetTheme(user.ProfileAccent);
            
            // Set desktop screen background INSTANTLY to user's accent before showing
            _desktopScreen.SetAccentBackground(userTheme);
        }
        
        // Update canvas background to user's accent
        if (_windowCanvas != null)
        {
            _windowCanvas.Background = CreateAccentGradientBackground();
        }
        
        // Load the user's published applications
        var appsLoaded = DOSI.Core.Applications.ApplicationManager.Instance.LoadUserApplications(user.Username);
        if (appsLoaded > 0)
        {
            System.Diagnostics.Debug.WriteLine($"Loaded {appsLoaded} user application(s) for {user.Username}");
        }
        
        // Update desktop welcome message
        _desktopScreen.UpdateWelcomeMessage();
        
        // Activate the desktop screen and make it hit-testable
        _desktopScreen.IsHitTestVisible = true;
        _desktopScreen.Activate();
        
        // Disable hit testing on login screen
        _loginScreen.IsHitTestVisible = false;
        
        // Crossfade from login to desktop
        var duration = TimeSpan.FromMilliseconds(500);
        
        // Fade in desktop
        _desktopScreen.Transitions = new Transitions
        {
            new DoubleTransition
            {
                Property = OpacityProperty,
                Duration = duration,
                Easing = new CubicEaseInOut()
            }
        };
        _desktopScreen.Opacity = 1;
        
        // Fade out login
        _loginScreen.Transitions = new Transitions
        {
            new DoubleTransition
            {
                Property = OpacityProperty,
                Duration = duration,
                Easing = new CubicEaseInOut()
            }
        };
        _loginScreen.Opacity = 0;
        
        await Task.Delay(duration);
        
        // Remove login screen after transition
        _windowCanvas?.Children.Remove(_loginScreen);
        _loginScreen = null;
    }
    
    private void OnMainWindowKeyDown(object? sender, KeyEventArgs e)
    {
        // CTRL+T opens a new DosiTerminal
        if (e.Key == Key.T && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            OpenNewTerminal();
            e.Handled = true;
        }
    }
    
    private void OpenNewTerminal()
    {
        if (_windowCanvas == null) return;
        
        var terminal = new DosiTerminal();
        _windowCanvas.Children.Add(terminal);
        
        // Position new windows with a slight offset from the last window
        var windowCount = WindowManager.Instance.Windows.Count;
        var offset = (windowCount - 1) * 30;
        Canvas.SetLeft(terminal, 100 + offset);
        Canvas.SetTop(terminal, 100 + offset);
    }
    
    private static IBrush CreateAccentGradientBackground()
    {
        var theme = AccentManager.Instance.CurrentTheme;
        var primaryColor = theme.Primary;
        
        // Create lighter version for center (add white/brightness)
        var lightCenter = Color.FromRgb(
            (byte)Math.Min(255, primaryColor.R + 60),
            (byte)Math.Min(255, primaryColor.G + 60),
            (byte)Math.Min(255, primaryColor.B + 60)
        );
        
        // Create darker version for edges
        var darkEdge = Color.FromRgb(
            (byte)Math.Max(0, primaryColor.R - 40),
            (byte)Math.Max(0, primaryColor.G - 40),
            (byte)Math.Max(0, primaryColor.B - 40)
        );
        
        // Create radial gradient - lighter center, darker edges
        var gradient = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.7, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.7, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop { Color = lightCenter, Offset = 0.0 },
                new GradientStop { Color = primaryColor, Offset = 0.5 },
                new GradientStop { Color = darkEdge, Offset = 1.0 }
            }
        };
        
        return gradient;
    }

    private async void StartBootToLoginTransition()
    {
        // Wait 3 seconds while boot screen is visible
        await Task.Delay(3000);

        if (_bootScreen == null || _loginScreen == null || _windowCanvas == null)
            return;

        // Duration of crossfade animation
        const int crossfadeDurationMs = 800;

        // Create fade out animation for boot screen
        var fadeOutAnimation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(crossfadeDurationMs),
            Easing = new CubicEaseInOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0d),
                    Setters = { new Setter(OpacityProperty, 1d) }
                },
                new KeyFrame
                {
                    Cue = new Cue(1d),
                    Setters = { new Setter(OpacityProperty, 0d) }
                }
            }
        };

        // Create fade in animation for login screen
        var fadeInAnimation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(crossfadeDurationMs),
            Easing = new CubicEaseInOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0d),
                    Setters = { new Setter(OpacityProperty, 0d) }
                },
                new KeyFrame
                {
                    Cue = new Cue(1d),
                    Setters = { new Setter(OpacityProperty, 1d) }
                }
            }
        };

        // Run both animations simultaneously for crossfade effect
        var fadeOutTask = fadeOutAnimation.RunAsync(_bootScreen);
        var fadeInTask = fadeInAnimation.RunAsync(_loginScreen);

        await Task.WhenAll(fadeOutTask, fadeInTask);

        // Ensure login screen stays visible after animation
        _loginScreen.Opacity = 1;

        // Login screen is now fully visible - dispose of boot screen
        _bootScreen.Deactivate();
        _windowCanvas.Children.Remove(_bootScreen);
        _bootScreen = null;
        
        // Enable interaction on login screen now that boot is complete
        _loginScreen.EnableInteraction();
        
        // Focus the main window to ensure input is received
        this.Focus();
    }
}