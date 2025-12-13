using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using DOSI.Core.Accent;

namespace DOSI.Core.Windowing;

/// <summary>
/// A fully custom OS-like window UI for the DOSI system.
/// Provides custom window chrome, title bar, and window controls.
/// </summary>
public class DosiWindow : ContentControl
{
    //private const int BorderSize = 5;
    private const int TitleBarHeight = 24;
    private const int WindowButtonWidth = 20;

    // Window properties
    public static readonly StyledProperty<string> WindowTitleProperty =
        AvaloniaProperty.Register<DosiWindow, string>(nameof(WindowTitle), "Window");

    public static readonly StyledProperty<bool> IsMaximizedProperty =
        AvaloniaProperty.Register<DosiWindow, bool>(nameof(IsMaximized));

    public static readonly StyledProperty<Guid> WindowIdProperty =
        AvaloniaProperty.Register<DosiWindow, Guid>(nameof(WindowId), Guid.NewGuid());

    public static readonly StyledProperty<Color> TitleBarColorProperty =
        AvaloniaProperty.Register<DosiWindow, Color>(nameof(TitleBarColor), AccentManager.Instance.CurrentTheme.Primary);

    public static readonly StyledProperty<Color> BorderColorProperty =
        AvaloniaProperty.Register<DosiWindow, Color>(nameof(BorderColor), AccentManager.Instance.CurrentTheme.Dark);

    public static readonly StyledProperty<object?> WindowContentProperty =
        AvaloniaProperty.Register<DosiWindow, object?>(nameof(WindowContent));

    public string WindowTitle
    {
        get => GetValue(WindowTitleProperty);
        set => SetValue(WindowTitleProperty, value);
    }

    public bool IsMaximized
    {
        get => GetValue(IsMaximizedProperty);
        set => SetValue(IsMaximizedProperty, value);
    }

    public Guid WindowId
    {
        get => GetValue(WindowIdProperty);
        set => SetValue(WindowIdProperty, value);
    }

    public Color TitleBarColor
    {
        get => GetValue(TitleBarColorProperty);
        set => SetValue(TitleBarColorProperty, value);
    }

    public Color BorderColor
    {
        get => GetValue(BorderColorProperty);
        set => SetValue(BorderColorProperty, value);
    }

    public object? WindowContent
    {
        get => GetValue(WindowContentProperty);
        set => SetValue(WindowContentProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        
        if (change.Property == WindowContentProperty)
        {
            // Update the content border with the user's content
            if (_contentBorder != null && change.NewValue is Control newContent)
            {
                _contentBorder.Child = newContent;
            }
            else if (_contentBorder is not null && change.NewValue is null)
            {
                _contentBorder.Child = null;
            }
        }
    }

    // Window state
    private Point _dragStartPosition;
    private Point _windowStartPosition;
    private bool _isDragging;
    private bool _isResizing;
    private bool _isAnimating;
    private bool _hasPlayedOpenAnimation;
    private ResizeEdge _resizeEdge = ResizeEdge.None;
    
    // Restore state for maximize
    private Rect _preMaximizedBounds;
    
    // Color animation state
    private bool _isColorAnimating;
    private Color _targetTitleBarColor;
    private Color _targetBorderColor;

    // UI Components
    private Grid? _mainGrid;
    private Border? _windowBorder;
    private Border? _titleBarBorder;
    private Grid? _titleBarGrid;
    private TextBlock? _titleText;
    private Button? _minimizeButton;
    private Button? _maximizeButton;
    private Button? _closeButton;
    private Border? _contentBorder;

    public DosiWindow()
    {
        WindowId = Guid.NewGuid();
        Focusable = true; // Make window focusable to receive key events
        ClipToBounds = false; // Allow shadow to extend beyond window bounds
        
        // Initialize colors to current theme (not the static default from property registration)
        var currentTheme = AccentManager.Instance.CurrentTheme;
        TitleBarColor = currentTheme.Primary;
        BorderColor = currentTheme.Primary;
        
        // Also initialize target colors to prevent animation on first focus
        _targetTitleBarColor = currentTheme.Primary;
        _targetBorderColor = currentTheme.Primary;
        
        InitializeWindow();
        
        // Auto-register with WindowManager
        WindowManager.Instance.RegisterWindow(this, WindowTitle);
        
        // Play opening animation after attached to visual tree
        this.AttachedToVisualTree += (_, _) => PlayOpenAnimation();
    }

    private async void PlayOpenAnimation()
    {
        // Only play once
        if (_hasPlayedOpenAnimation) return;
        _hasPlayedOpenAnimation = true;
        _isAnimating = true;
        
        // Set initial state
        Opacity = 0;
        
        // Wait a frame for layout to complete
        await Task.Delay(16);
        
        // Simple fade in animation
        var startTime = DateTime.Now;
        var duration = 200.0;
        
        while ((DateTime.Now - startTime).TotalMilliseconds < duration)
        {
            var progress = Math.Min(1.0, (DateTime.Now - startTime).TotalMilliseconds / duration);
            var easedProgress = 1 - Math.Pow(1 - progress, 2); // QuadraticEaseOut
            Opacity = easedProgress;
            await Task.Delay(8);
        }
        
        // Ensure final state
        Opacity = 1;
        _isAnimating = false;
    }

    private void InitializeWindow()
    {
        // Create main layout grid
        var mainGridContent = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            ColumnDefinitions = new ColumnDefinitions("*"),
            ClipToBounds = true // Clip all child controls within the window
        };

        // Create title bar
        _titleBarGrid = new Grid
        {
            Height = TitleBarHeight,
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto,Auto") // Spacer, Title (centered), Min, Max, Close
        };

        _titleText = new TextBlock
        {
            Text = WindowTitle,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis, // Truncate with ellipsis when too small
            FontSize = 13,
            FontWeight = FontWeight.Medium,
            Margin = new Thickness(5, 0, 5, 0) // Add some padding
        };

        // Add left spacer to balance the buttons on the right
        var leftSpacer = new Border { Width = 60 }; // Approximate width of 3 buttons
        Grid.SetColumn(leftSpacer, 0);
        _titleBarGrid.Children.Add(leftSpacer);

        Grid.SetColumn(_titleText, 1);
        _titleBarGrid.Children.Add(_titleText);

        // Create ellipse window buttons (from left to right: minimize, maximize, close)
        // Minimize button (green) - leftmost
        _minimizeButton = CreateEllipseButton(Color.FromRgb(39, 201, 63), 2, MinimizeWindow);
        _titleBarGrid.Children.Add(_minimizeButton);

        // Maximize button (yellow) - middle
        _maximizeButton = CreateEllipseButton(Color.FromRgb(255, 189, 46), 3, () =>
        {
            WindowManager.Instance.SetFocus(WindowId);
            ToggleMaximize();
        });
        _titleBarGrid.Children.Add(_maximizeButton);

        // Close button (red) - rightmost
        _closeButton = CreateEllipseButton(Color.FromRgb(255, 95, 87), 4, CloseWindow);
        _titleBarGrid.Children.Add(_closeButton);

        // Wrap title bar in border with rounded top corners to match window chrome
        _titleBarBorder = new Border
        {
            Background = new SolidColorBrush(TitleBarColor),
            CornerRadius = new CornerRadius(6, 6, 0, 0), // Match inner radius of window border
            Child = _titleBarGrid,
            ClipToBounds = true
        };

        // Add title bar to main grid
        Grid.SetRow(_titleBarBorder, 0);
        mainGridContent.Children.Add(_titleBarBorder);

        // Create content area with square bottom corners
        _contentBorder = new Border
        {
            Background = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            ClipToBounds = true // Clip child controls to content area
        };

        Grid.SetRow(_contentBorder, 1);
        mainGridContent.Children.Add(_contentBorder);

        // Create root panel to hold shadow and window - must not clip
        _mainGrid = new Grid
        {
            ClipToBounds = false
        };
        
        // Shadow layer - a separate border behind the window that renders the shadow
        var shadowBorder = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), // Nearly transparent but needed for shadow
            CornerRadius = new CornerRadius(8, 8, 0, 0),
            Margin = new Thickness(24, 20, 24, 28),
            IsHitTestVisible = false,
            BoxShadow = new BoxShadows(
                new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = 8,
                    Blur = 24,
                    Spread = 2,
                    Color = Color.FromArgb(160, 0, 0, 0)
                },
                new[]
                {
                    new BoxShadow
                    {
                        OffsetX = 0,
                        OffsetY = 2,
                        Blur = 8,
                        Spread = 0,
                        Color = Color.FromArgb(80, 0, 0, 0)
                    }
                }
            )
        };
        
        // Window border (the actual visible window) - add margin for shadow space
        _windowBorder = new Border
        {
            Background = new SolidColorBrush(TitleBarColor), // Fill corners with title bar color
            BorderBrush = new SolidColorBrush(BorderColor),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(8, 8, 0, 0),
            Child = mainGridContent,
            Margin = new Thickness(24, 20, 24, 28),
            ClipToBounds = true // Clip content to window bounds
        };

        // Add shadow layer first (behind), then window on top
        _mainGrid.Children.Add(shadowBorder);
        _mainGrid.Children.Add(_windowBorder);


        // Set main content
        Content = _mainGrid;

        // Subscribe to property changes
        this.PropertyChanged += DosiWindow_PropertyChanged;
        
        // Subscribe to accent theme changes
        AccentManager.Instance.ThemeChanged += (_, e) =>
        {
            UpdateWindowColors(e.Theme);
        };
        
        // Subscribe to focus changes to update window appearance
        WindowManager.Instance.FocusChanged += (_, _) =>
        {
            UpdateWindowColors(AccentManager.Instance.CurrentTheme);
        };
        
        // Add event handlers
        // Use AddHandler with tunneling (handledEventsToo) to catch clicks on child controls
        // This ensures window is brought to front even when clicking child controls
        this.AddHandler(PointerPressedEvent, OnPointerPressedTunneling, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        this.PointerPressed += OnPointerPressed;
        this.PointerMoved += OnPointerMoved;
        this.PointerReleased += OnPointerReleased;
        this.AddHandler(KeyDownEvent, OnKeyDown, handledEventsToo: true);
    }

    private void OnPointerPressedTunneling(object? sender, PointerPressedEventArgs e)
    {
        // Don't handle input during animation
        if (_isAnimating) return;
        
        // Always bring window to front when clicked anywhere (including child controls)
        // This happens during tunneling phase, before the event reaches child controls
        var previousFocusedWindow = WindowManager.Instance.FocusedWindow;
        var wasAlreadyFocused = previousFocusedWindow?.WindowId == WindowId;
        
        if (!wasAlreadyFocused)
        {
            WindowManager.Instance.SetFocus(WindowId);
        }
        
        // Don't mark as handled - let the event continue to child controls
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        // Only handle Tab key for focus cycling within this window
        if (e.Key != Key.Tab) return;
        
        // Only handle if this window is focused in WindowManager
        var focusedWindowInfo = WindowManager.Instance.FocusedWindow;
        if (focusedWindowInfo == null || focusedWindowInfo.WindowId != WindowId)
        {
            // This window is NOT the focused window - mark as handled to prevent
            // Avalonia's default tab navigation from cycling to controls in this window
            e.Handled = true;
            return;
        }
        
        // This IS the focused window - handle Tab cycling within it
        
        // Get all focusable controls within the content area
        var focusableControls = GetFocusableControls(_contentBorder).ToList();
        if (focusableControls.Count == 0)
        {
            e.Handled = true;
            return;
        }
        
        // Find currently focused control
        var topLevel = TopLevel.GetTopLevel(this);
        var currentlyFocused = topLevel?.FocusManager?.GetFocusedElement() as Control;
        
        // Check if the window itself is focused or if focus is in this window's controls
        var isWindowItself = currentlyFocused == this;
        var isInThisWindow = currentlyFocused != null && IsControlInThisWindow(currentlyFocused);
        
        if (isWindowItself || !isInThisWindow)
        {
            // Window itself is focused or focus is not in this window's content
            // Focus the first (or last for Shift+Tab) control
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                focusableControls[focusableControls.Count - 1].Focus();
            }
            else
            {
                focusableControls[0].Focus();
            }
            e.Handled = true;
            return;
        }
        
        var currentIndex = focusableControls.IndexOf(currentlyFocused!);
        if (currentIndex < 0) currentIndex = -1; // Not found in our list
        
        int nextIndex;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            // Shift+Tab: go backwards
            nextIndex = currentIndex <= 0 ? focusableControls.Count - 1 : currentIndex - 1;
        }
        else
        {
            // Tab: go forwards
            nextIndex = currentIndex >= focusableControls.Count - 1 ? 0 : currentIndex + 1;
        }
        
        focusableControls[nextIndex].Focus();
        e.Handled = true;
    }

    private bool IsControlInThisWindow(Control control)
    {
        var parent = control.Parent;
        while (parent != null)
        {
            if (parent == _contentBorder)
                return true;
            parent = (parent as Control)?.Parent;
        }
        return false;
    }

    private IEnumerable<Control> GetFocusableControls(Control? root)
    {
        if (root == null) yield break;
        
        if (root.Focusable && root.IsVisible && root.IsEnabled)
            yield return root;
        
        if (root is Panel panel)
        {
            foreach (var child in panel.Children.OfType<Control>())
            {
                foreach (var focusable in GetFocusableControls(child))
                    yield return focusable;
            }
        }
        else if (root is ContentControl contentControl && contentControl.Content is Control content)
        {
            foreach (var focusable in GetFocusableControls(content))
                yield return focusable;
        }
        else if (root is Border { Child: { } borderChild })
        {
            foreach (var focusable in GetFocusableControls(borderChild))
                yield return focusable;
        }
    }

    private Button CreateEllipseButton(Color color, int column, Action? onClick = null)
    {
        const double ellipseSize = 12;
        
        var ellipse = new Avalonia.Controls.Shapes.Ellipse
        {
            Width = ellipseSize,
            Height = ellipseSize,
            Fill = new SolidColorBrush(color),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        
        var button = new Button
        {
            Content = ellipse,
            Width = 20,
            Height = TitleBarHeight,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Margin = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };

        Grid.SetColumn(button, column);

        if (onClick != null)
        {
            button.Click += (_, _) => onClick();
        }
        
        // Hover effect - brighten on hover
        var originalColor = color;
        var hoverColor = Color.FromRgb(
            (byte)Math.Min(255, color.R + 30),
            (byte)Math.Min(255, color.G + 30),
            (byte)Math.Min(255, color.B + 30)
        );
        
        button.AddHandler(Control.PointerEnteredEvent, (_, _) =>
        {
            ellipse.Fill = new SolidColorBrush(hoverColor);
        }, handledEventsToo: true);

        button.AddHandler(Control.PointerExitedEvent, (_, _) =>
        {
            ellipse.Fill = new SolidColorBrush(originalColor);
        }, handledEventsToo: true);

        return button;
    }

    private void DosiWindow_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == WindowTitleProperty && _titleText != null)
        {
            _titleText.Text = WindowTitle;
        }
        else if (e.Property == TitleBarColorProperty)
        {
            if (_titleBarBorder != null)
            {
                _titleBarBorder.Background = new SolidColorBrush(TitleBarColor);
            }
            // Also update window border background to match title bar (fills corners)
            if (_windowBorder != null)
            {
                _windowBorder.Background = new SolidColorBrush(TitleBarColor);
            }
        }
        else if (e.Property == BorderColorProperty)
        {
            // Update border brush on window border
            if (_windowBorder != null)
            {
                _windowBorder.BorderBrush = new SolidColorBrush(BorderColor);
            }
        }
    }

    private void UpdateWindowColors(AccentTheme theme)
    {
        var isFocused = WindowManager.Instance.FocusedWindow?.WindowId == WindowId;
        
        Color newTargetTitleBarColor;
        Color newTargetBorderColor;
        
        if (isFocused)
        {
            // Focused: use primary color for both title bar and border for cohesive look
            newTargetTitleBarColor = theme.Primary;
            newTargetBorderColor = theme.Primary; // Match title bar exactly
        }
        else
        {
            // Unfocused: use darker variations for a muted appearance
            var darkenedColor = Color.FromRgb(
                (byte)Math.Max(0, theme.Primary.R - 50),
                (byte)Math.Max(0, theme.Primary.G - 50),
                (byte)Math.Max(0, theme.Primary.B - 50)
            );
            newTargetTitleBarColor = darkenedColor;
            newTargetBorderColor = darkenedColor; // Match title bar exactly
        }
        
        // Check if colors are actually different before animating
        if (newTargetTitleBarColor == TitleBarColor && newTargetBorderColor == BorderColor)
            return;
        
        // Update target colors - the animation will pick these up
        _targetTitleBarColor = newTargetTitleBarColor;
        _targetBorderColor = newTargetBorderColor;
        
        // Start animation if not already running
        if (!_isColorAnimating)
        {
            AnimateColorTransition();
        }
    }

    private async void AnimateColorTransition()
    {
        _isColorAnimating = true;
        
        var startTitleBar = TitleBarColor;
        var startBorder = BorderColor;
        var targetTitleBar = _targetTitleBarColor;
        var targetBorder = _targetBorderColor;
        
        var duration = 400.0;
        var startTime = DateTime.Now;
        
        while ((DateTime.Now - startTime).TotalMilliseconds < duration)
        {
            // Check if target changed during animation - if so, update our targets
            if (targetTitleBar != _targetTitleBarColor || targetBorder != _targetBorderColor)
            {
                // Restart with new targets from current position
                startTitleBar = TitleBarColor;
                startBorder = BorderColor;
                targetTitleBar = _targetTitleBarColor;
                targetBorder = _targetBorderColor;
                startTime = DateTime.Now;
            }
            
            var progress = Math.Min(1.0, (DateTime.Now - startTime).TotalMilliseconds / duration);
            var easedProgress = 1 - Math.Pow(1 - progress, 3); // Cubic ease out
            
            var currentTitleBar = InterpolateColor(startTitleBar, targetTitleBar, easedProgress);
            var currentBorder = InterpolateColor(startBorder, targetBorder, easedProgress);
            
            SetValue(TitleBarColorProperty, currentTitleBar);
            SetValue(BorderColorProperty, currentBorder);
            
            await Task.Delay(16);
        }
        
        // Ensure final values are set
        SetValue(TitleBarColorProperty, _targetTitleBarColor);
        SetValue(BorderColorProperty, _targetBorderColor);
        
        _isColorAnimating = false;
    }

    private static Color InterpolateColor(Color from, Color to, double progress)
    {
        return Color.FromRgb(
            (byte)(from.R + (to.R - from.R) * progress),
            (byte)(from.G + (to.G - from.G) * progress),
            (byte)(from.B + (to.B - from.B) * progress)
        );
    }

    private const int ShadowMargin = 24;
    private const int ShadowMarginTop = 20;
    private const int ShadowMarginBottom = 24;

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // Don't handle input during animation
        if (_isAnimating) return;
        
        // Window focus is already handled by OnPointerPressedTunneling
        // This handler only deals with window-specific interactions (resize, drag, etc.)
        
        var point = e.GetPosition(this);

        // Check resize edges FIRST (before title bar) so resizing works at minimum size
        if (!IsMaximized)
        {
            var resizeEdge = GetResizeEdgeAtPoint(point);
            if (resizeEdge != ResizeEdge.None)
            {
                _isResizing = true;
                _resizeEdge = resizeEdge;
                _dragStartPosition = e.GetPosition(this.Parent as Visual);
                
                // Capture pointer for smooth resizing
                e.Pointer.Capture(this);
                e.Handled = true;
                return;
            }
        }

        // Account for shadow margin when detecting title bar area
        var titleBarTop = ShadowMarginTop;
        var titleBarBottom = ShadowMarginTop + TitleBarHeight;
        var titleBarRight = this.Bounds.Width - ShadowMargin - (WindowButtonWidth * 3);

        // Check if clicking on title bar for dragging
        if (point.Y >= titleBarTop && point.Y < titleBarBottom && 
            point.X >= ShadowMargin && point.X < titleBarRight)
        {
            if (e.ClickCount == 2)
            {
                // Focus and bring to front first, then maximize/restore
                WindowManager.Instance.SetFocus(WindowId);
                ToggleMaximize();
                e.Handled = true;
                return;
            }

            // Don't allow dragging when maximized
            if (IsMaximized)
            {
                e.Handled = true;
                return;
            }

            _isDragging = true;
            // Get position relative to parent (Canvas)
            _dragStartPosition = e.GetPosition(this.Parent as Visual);
            _windowStartPosition = new Point(Canvas.GetLeft(this), Canvas.GetTop(this));
            
            // Capture pointer for smooth dragging
            e.Pointer.Capture(this);
            e.Handled = true;
        }
        // If clicking in content area (not title bar, not resize edge), 
        // don't mark as handled so child controls can receive focus
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_isDragging)
        {
            // Get position relative to parent (Canvas)
            var currentPosition = e.GetPosition(this.Parent as Visual);
            var delta = currentPosition - _dragStartPosition;
            
            var newLeft = _windowStartPosition.X + delta.X;
            var newTop = _windowStartPosition.Y + delta.Y;
            
            // Clamp window position so title bar stays within canvas bounds
            if (this.Parent is Canvas canvas)
            {
                var canvasWidth = canvas.Bounds.Width;
                var canvasHeight = canvas.Bounds.Height;
                var windowWidth = double.IsNaN(this.Width) ? this.Bounds.Width : this.Width;
                
                // Calculate the visible title bar area (accounting for shadow margins)
                var titleBarLeft = newLeft + ShadowMargin;
                var titleBarRight = newLeft + windowWidth - ShadowMargin;
                var titleBarTop = newTop + ShadowMarginTop;
                var titleBarBottom = newTop + ShadowMarginTop + TitleBarHeight;
                
                // Clamp so at least part of the title bar is always visible
                // Left edge: title bar right edge must be at least 100px inside canvas
                if (titleBarRight < 100)
                    newLeft = 100 - (windowWidth - ShadowMargin);
                
                // Right edge: title bar left edge must be at least 50px from right edge
                if (titleBarLeft > canvasWidth - 50)
                    newLeft = canvasWidth - 50 - ShadowMargin;
                
                // Top edge: title bar top must not go above canvas
                if (titleBarTop < 0)
                    newTop = -ShadowMarginTop;
                
                // Bottom edge: title bar bottom must not go below canvas
                if (titleBarBottom > canvasHeight)
                    newTop = canvasHeight - ShadowMarginTop - TitleBarHeight;
                
                Canvas.SetLeft(this, newLeft);
                Canvas.SetTop(this, newTop);
            }
            else
            {
                // Fallback to Margin for non-Canvas parents
                this.Margin = new Thickness(newLeft, newTop, 0, 0);
            }
            e.Handled = true;
        }

        if (_isResizing)
        {
            var currentPosition = e.GetPosition(this.Parent as Visual);
            var delta = currentPosition - _dragStartPosition;
            ResizeWindow(delta, _resizeEdge);
            // Update the start position for next frame to track cursor accurately
            _dragStartPosition = currentPosition;
            e.Handled = true;
        }

        // Update cursor based on position relative to this control
        var localPoint = e.GetPosition(this);
        var edge = GetResizeEdgeAtPoint(localPoint);
        if (edge != ResizeEdge.None && !_isDragging && !_isResizing)
        {
            this.Cursor = GetCursorForEdge(edge);
        }
        else if (!_isDragging && !_isResizing)
        {
            this.Cursor = new Cursor(StandardCursorType.Arrow);
        }
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDragging = false;
        _isResizing = false;
        _resizeEdge = ResizeEdge.None;
        this.Cursor = new Cursor(StandardCursorType.Arrow);
        
        // Release pointer capture
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    private ResizeEdge GetResizeEdgeAtPoint(Point point)
    {
        var bounds = this.Bounds;
        var edge = ResizeEdge.None;
        
        // Account for shadow margin - resize edges are inside the shadow area
        var innerLeft = ShadowMargin;
        var innerTop = ShadowMarginTop;
        var innerRight = bounds.Width - ShadowMargin;
        var innerBottom = bounds.Height - ShadowMarginBottom;
        
        // Resize handle size - make it large enough for easy grabbing
        var resizeHandleSize = 10;

        // Check if point is within the window area (inside shadow margins)
        var isInsideWindow = point.X >= innerLeft && point.X <= innerRight &&
                             point.Y >= innerTop && point.Y <= innerBottom;
        
        if (!isInsideWindow) return ResizeEdge.None;

        // Top edge - only detect in the very top edge area (4px)
        if (point.Y >= innerTop && point.Y < innerTop + 4)
            edge |= ResizeEdge.Top;
        
        // Bottom edge - detect within resize handle size from the bottom
        // This works even at minimum height because we check from innerBottom
        if (point.Y > innerBottom - resizeHandleSize && point.Y <= innerBottom)
            edge |= ResizeEdge.Bottom;
        
        // Left edge
        if (point.X >= innerLeft && point.X < innerLeft + resizeHandleSize)
            edge |= ResizeEdge.Left;
        
        // Right edge
        if (point.X > innerRight - resizeHandleSize && point.X <= innerRight)
            edge |= ResizeEdge.Right;

        return edge;
    }

    private Cursor GetCursorForEdge(ResizeEdge edge)
    {
        return edge switch
        {
            ResizeEdge.Top => new Cursor(StandardCursorType.TopSide),
            ResizeEdge.Bottom => new Cursor(StandardCursorType.BottomSide),
            ResizeEdge.Left => new Cursor(StandardCursorType.LeftSide),
            ResizeEdge.Right => new Cursor(StandardCursorType.RightSide),
            ResizeEdge.TopLeft => new Cursor(StandardCursorType.TopLeftCorner),
            ResizeEdge.TopRight => new Cursor(StandardCursorType.TopRightCorner),
            ResizeEdge.BottomLeft => new Cursor(StandardCursorType.BottomLeftCorner),
            ResizeEdge.BottomRight => new Cursor(StandardCursorType.BottomRightCorner),
            _ => new Cursor(StandardCursorType.Arrow)
        };
    }

    private void ResizeWindow(Point delta, ResizeEdge edge)
    {
        var currentX = double.IsNaN(Canvas.GetLeft(this)) ? 0 : Canvas.GetLeft(this);
        var currentY = double.IsNaN(Canvas.GetTop(this)) ? 0 : Canvas.GetTop(this);
        var currentWidth = double.IsNaN(this.Width) ? this.Bounds.Width : this.Width;
        var currentHeight = double.IsNaN(this.Height) ? this.Bounds.Height : this.Height;

        var newX = currentX;
        var newY = currentY;
        var newWidth = currentWidth;
        var newHeight = currentHeight;

        // Calculate minimum width based on title text + buttons + margins
        var minWidth = CalculateMinimumWidth();
        // Minimum height = title bar + shadow margins (content area can shrink to 0)
        var minHeight = TitleBarHeight + ShadowMarginTop + ShadowMarginBottom + 4; // +4 for border

        if ((edge & ResizeEdge.Top) == ResizeEdge.Top)
        {
            var proposedHeight = newHeight - delta.Y;
            if (proposedHeight >= minHeight)
            {
                newY += delta.Y;
                newHeight = proposedHeight;
            }
        }
        if ((edge & ResizeEdge.Bottom) == ResizeEdge.Bottom)
        {
            newHeight = Math.Max(minHeight, newHeight + delta.Y);
        }
        if ((edge & ResizeEdge.Left) == ResizeEdge.Left)
        {
            var proposedWidth = newWidth - delta.X;
            if (proposedWidth >= minWidth)
            {
                newX += delta.X;
                newWidth = proposedWidth;
            }
        }
        if ((edge & ResizeEdge.Right) == ResizeEdge.Right)
        {
            newWidth = Math.Max(minWidth, newWidth + delta.X);
        }

        // Apply changes
        if (this.Parent is Canvas)
        {
            Canvas.SetLeft(this, newX);
            Canvas.SetTop(this, newY);
        }
        this.Width = newWidth;
        this.Height = newHeight;
    }

    private double CalculateMinimumWidth()
    {
        // Base minimum: shadow margins + border
        var baseWidth = ShadowMargin * 2 + 4;
        
        // Add width for the 3 window buttons (20px each) + some spacing
        var buttonsWidth = WindowButtonWidth * 3 + 10;
        
        // Calculate title text width
        var titleWidth = 0.0;
        if (_titleText != null && !string.IsNullOrEmpty(WindowTitle))
        {
            // Measure the text
            var formattedText = new FormattedText(
                WindowTitle,
                global::System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(_titleText.FontFamily, _titleText.FontStyle, _titleText.FontWeight, _titleText.FontStretch),
                _titleText.FontSize,
                Brushes.White
            );
            titleWidth = formattedText.Width + 20; // Add padding
        }
        
        // Total minimum = shadow margins + max of (title width, buttons width) + left spacer
        var contentWidth = Math.Max(titleWidth + 60, buttonsWidth + 60); // 60 is left spacer width
        
        return baseWidth + contentWidth;
    }

    private void MinimizeWindow()
    {
        // Minimize logic - can be extended based on parent container
        this.IsVisible = false;
    }

    private async void ToggleMaximize()
    {
        if (_isAnimating) return;
        
        if (this.Parent is not Control parent) return;
        
        _isDragging = false;

        var currentLeft = Canvas.GetLeft(this);
        var currentTop = Canvas.GetTop(this);
        var currentWidth = double.IsNaN(this.Width) ? this.Bounds.Width : this.Width;
        var currentHeight = double.IsNaN(this.Height) ? this.Bounds.Height : this.Height;

        if (IsMaximized)
        {
            // Restore to previous size and position with animation
            _isAnimating = true;
            
            // Set final values immediately
            Canvas.SetLeft(this, _preMaximizedBounds.X);
            Canvas.SetTop(this, _preMaximizedBounds.Y);
            Width = _preMaximizedBounds.Width;
            Height = _preMaximizedBounds.Height;
            
            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(400),
                Easing = new ExponentialEaseInOut(),
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0d),
                        Setters =
                        {
                            new Setter(Canvas.LeftProperty, currentLeft),
                            new Setter(Canvas.TopProperty, currentTop),
                            new Setter(WidthProperty, currentWidth),
                            new Setter(HeightProperty, currentHeight)
                        }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1d),
                        Setters =
                        {
                            new Setter(Canvas.LeftProperty, _preMaximizedBounds.X),
                            new Setter(Canvas.TopProperty, _preMaximizedBounds.Y),
                            new Setter(WidthProperty, _preMaximizedBounds.Width),
                            new Setter(HeightProperty, _preMaximizedBounds.Height)
                        }
                    }
                }
            };

            await animation.RunAsync(this);
            IsMaximized = false;
            _isAnimating = false;
            
            // Restore focus to this window so Tab cycling works
            this.Focus();
        }
        else
        {
            // Save current state
            _preMaximizedBounds = new Rect(currentLeft, currentTop, currentWidth, currentHeight);
            
            _isAnimating = true;
            
            // Calculate target bounds accounting for shadow margins
            // The window needs negative position so the actual content fills the canvas
            // while the shadow extends outside the canvas bounds
            var targetLeft = (double)-ShadowMargin;
            var targetTop = (double)-ShadowMarginTop;
            var targetWidth = parent.Bounds.Width + ShadowMargin + ShadowMargin;
            var targetHeight = parent.Bounds.Height + ShadowMarginTop + ShadowMarginBottom;
            
            // Set final values immediately
            Canvas.SetLeft(this, targetLeft);
            Canvas.SetTop(this, targetTop);
            Width = targetWidth;
            Height = targetHeight;
            
            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(400),
                Easing = new ExponentialEaseInOut(),
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0d),
                        Setters =
                        {
                            new Setter(Canvas.LeftProperty, currentLeft),
                            new Setter(Canvas.TopProperty, currentTop),
                            new Setter(WidthProperty, currentWidth),
                            new Setter(HeightProperty, currentHeight)
                        }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1d),
                        Setters =
                        {
                            new Setter(Canvas.LeftProperty, targetLeft),
                            new Setter(Canvas.TopProperty, targetTop),
                            new Setter(WidthProperty, targetWidth),
                            new Setter(HeightProperty, targetHeight)
                        }
                    }
                }
            };

            await animation.RunAsync(this);
            IsMaximized = true;
            _isAnimating = false;
            
            // Restore focus to this window so Tab cycling works
            this.Focus();
        }
    }

    protected async void CloseWindow()
    {
        if (_isAnimating) return;
        _isAnimating = true;
        
        // Focus the window itself to remove focus from any child controls (stops timers like cursor blink)
        this.Focus();
        
        // Simple fade out animation
        var startOpacity = Opacity;
        var startTime = DateTime.Now;
        var duration = 150.0;
        
        while ((DateTime.Now - startTime).TotalMilliseconds < duration)
        {
            var progress = Math.Min(1.0, (DateTime.Now - startTime).TotalMilliseconds / duration);
            var easedProgress = progress * progress; // QuadraticEaseIn
            Opacity = startOpacity * (1 - easedProgress);
            await Task.Delay(8);
        }
        
        Opacity = 0;


        // Close logic - will notify window manager
        OnWindowClosing();
    }

    /// <summary>
    /// Called when the window is closing. Override or subscribe to events if needed.
    /// </summary>
    public event EventHandler<EventArgs>? Closing;

    public virtual void OnWindowClosing()
    {
        Closing?.Invoke(this, EventArgs.Empty);
        
        // Unregister from WindowManager
        WindowManager.Instance.UnregisterWindow(WindowId);
        
        // Remove from parent
        if (this.Parent is Panel panel)
        {
            panel.Children.Remove(this);
        }
    }

    [Flags]
    private enum ResizeEdge
    {
        None = 0,
        Left = 1,
        Right = 2,
        Top = 4,
        Bottom = 8,
        TopLeft = Left | Top,
        TopRight = Right | Top,
        BottomLeft = Left | Bottom,
        BottomRight = Right | Bottom
    }
}