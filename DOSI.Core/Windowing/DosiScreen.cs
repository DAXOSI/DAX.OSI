using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using DOSI.Core.Accent;

namespace DOSI.Core.Windowing;

public enum ScreenType
{
    Boot,
    Login,
    Desktop,
    LockScreen,
    Custom
}

public abstract class DosiScreen : Control
{
    private Panel? _rootPanel;
    private Border? _backgroundBorder;
    private Border? _transitionBackgroundBorder;
    private Panel? _contentPanel;
    private bool _isTransitioning;

    public static readonly StyledProperty<ScreenType> ScreenTypeProperty =
        AvaloniaProperty.Register<DosiScreen, ScreenType>(nameof(Type), ScreenType.Custom);

    public static readonly StyledProperty<string> ScreenNameProperty =
        AvaloniaProperty.Register<DosiScreen, string>(nameof(ScreenName), "Screen");

    public static readonly StyledProperty<bool> IsActiveProperty =
        AvaloniaProperty.Register<DosiScreen, bool>(nameof(IsActive));

    public ScreenType Type
    {
        get => GetValue(ScreenTypeProperty);
        set => SetValue(ScreenTypeProperty, value);
    }

    public string ScreenName
    {
        get => GetValue(ScreenNameProperty);
        set => SetValue(ScreenNameProperty, value);
    }

    public bool IsActive
    {
        get => GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public Panel? ContentPanel => _contentPanel;

    protected DosiScreen()
    {
        // Ensure screen is always behind windows (negative ZIndex)
        ZIndex = -1000;

        // Build the screen UI
        BuildScreenUi();

        // Note: Theme changes are handled via TransitionToAccentAsync for animated transitions
        // Do NOT subscribe to ThemeChanged here as it would cause instant background changes
    }

    private void BuildScreenUi()
    {
        _rootPanel = new Panel();

        // Background with gradient
        _backgroundBorder = new Border
        {
            Background = CreateAccentGradientBackground(),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch
        };

        // Transition background layer (initially transparent, used for cross-fade)
        _transitionBackgroundBorder = new Border
        {
            Background = Brushes.Transparent,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
            Opacity = 0
        };

        // Content panel for derived classes to add content
        _contentPanel = new Panel
        {
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch
        };

        _rootPanel.Children.Add(_backgroundBorder);
        _rootPanel.Children.Add(_transitionBackgroundBorder);
        _rootPanel.Children.Add(_contentPanel);

        // Add to visual tree
        VisualChildren.Add(_rootPanel);
        LogicalChildren.Add(_rootPanel);
    }

    private void UpdateBackground(AccentTheme theme)
    {
        if (_backgroundBorder != null)
        {
            _backgroundBorder.Background = CreateAccentGradientBackground(theme);
        }
    }
    
    /// <summary>
    /// Instantly sets the background to the specified accent theme without animation.
    /// </summary>
    public void SetAccentBackground(AccentTheme theme)
    {
        UpdateBackground(theme);
    }
    
    /// <summary>
    /// Instantly sets the background to the specified accent by name without animation.
    /// </summary>
    public void SetAccentBackground(string accentName)
    {
        var theme = AccentManager.Instance.GetTheme(accentName);
        if (theme != null)
        {
            UpdateBackground(theme);
        }
    }

    private static IBrush CreateAccentGradientBackground(AccentTheme? theme = null)
    {
        theme ??= AccentManager.Instance.CurrentTheme;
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

    /// <summary>
    /// Animates the background to transition to a new accent color.
    /// </summary>
    /// <param name="accentName">The name of the accent theme to transition to.</param>
    /// <param name="durationMs">Duration of the transition in milliseconds.</param>
    public async Task TransitionToAccentAsync(string accentName, int durationMs = 500)
    {
        var theme = AccentManager.Instance.GetTheme(accentName);
        if (theme != null)
        {
            await TransitionToAccentAsync(theme, durationMs);
        }
    }

    /// <summary>
    /// Animates the background to transition to a new accent theme.
    /// </summary>
    /// <param name="theme">The accent theme to transition to.</param>
    /// <param name="durationMs">Duration of the transition in milliseconds.</param>
    public async Task TransitionToAccentAsync(AccentTheme theme, int durationMs = 500)
    {
        if (_isTransitioning || _transitionBackgroundBorder == null || _backgroundBorder == null)
            return;

        _isTransitioning = true;

        try
        {
            // Set the new gradient on the transition layer and ensure it starts invisible
            _transitionBackgroundBorder.Transitions = null;
            _transitionBackgroundBorder.Background = CreateAccentGradientBackground(theme);
            _transitionBackgroundBorder.Opacity = 0;

            // Wait a frame for the opacity to apply
            await Task.Delay(16);

            // Create smooth fade-in transition for the new background
            _transitionBackgroundBorder.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(durationMs),
                    Easing = new CubicEaseInOut()
                }
            };

            // Wait another frame for transition to be registered
            await Task.Delay(16);

            // Fade in the transition layer
            _transitionBackgroundBorder.Opacity = 1;

            // Wait for animation to complete
            await Task.Delay(durationMs);

            // Swap backgrounds - set main background to new gradient and reset transition layer
            _backgroundBorder.Background = _transitionBackgroundBorder.Background;
            _transitionBackgroundBorder.Transitions = null;
            _transitionBackgroundBorder.Opacity = 0;
            _transitionBackgroundBorder.Background = Brushes.Transparent;
        }
        finally
        {
            _isTransitioning = false;
        }
    }

    /// <summary>
    /// Animates the background to transition to a new accent color using the primary color.
    /// </summary>
    /// <param name="primaryColor">The primary color to transition to.</param>
    /// <param name="durationMs">Duration of the transition in milliseconds.</param>
    public async Task TransitionToColorAsync(Color primaryColor, int durationMs = 500)
    {
        if (_isTransitioning || _transitionBackgroundBorder == null || _backgroundBorder == null)
            return;

        _isTransitioning = true;

        try
        {
            // Create a temporary theme with the color
            var tempTheme = new AccentTheme
            {
                Name = "Transition",
                Primary = primaryColor,
                Secondary = primaryColor,
                Light = primaryColor,
                Dark = primaryColor,
                Foreground = Colors.White
            };

            // Set the new gradient on the transition layer and ensure it starts invisible
            _transitionBackgroundBorder.Transitions = null;
            _transitionBackgroundBorder.Background = CreateAccentGradientBackground(tempTheme);
            _transitionBackgroundBorder.Opacity = 0;

            // Wait a frame for the opacity to apply
            await Task.Delay(16);

            // Create smooth fade-in transition for the new background
            _transitionBackgroundBorder.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(durationMs),
                    Easing = new CubicEaseInOut()
                }
            };

            // Wait another frame for transition to be registered
            await Task.Delay(16);

            // Fade in the transition layer
            _transitionBackgroundBorder.Opacity = 1;

            // Wait for animation to complete
            await Task.Delay(durationMs);

            // Swap backgrounds - set main background to new gradient and reset transition layer
            _backgroundBorder.Background = _transitionBackgroundBorder.Background;
            _transitionBackgroundBorder.Transitions = null;
            _transitionBackgroundBorder.Opacity = 0;
            _transitionBackgroundBorder.Background = Brushes.Transparent;
        }
        finally
        {
            _isTransitioning = false;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsActiveProperty)
        {
            IsVisible = IsActive;
            if (IsActive)
            {
                OnScreenActivated();
            }
            else
            {
                OnScreenDeactivated();
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // Fill available space
        _rootPanel?.Measure(availableSize);
        return availableSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        // Fill available space
        _rootPanel?.Arrange(new Rect(finalSize));
        return finalSize;
    }

    protected virtual void OnScreenActivated()
    {
        // Override in derived classes
    }

    protected virtual void OnScreenDeactivated()
    {
        // Override in derived classes
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}