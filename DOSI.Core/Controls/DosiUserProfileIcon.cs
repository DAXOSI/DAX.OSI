using System.Globalization;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using DOSI.Core.Accent;
using DOSI.Core.Users;

namespace DOSI.Core.Controls;

public class DosiUserProfileIcon : Control
{
    private bool _isHovered;
    private bool _isPressed;
    private ScaleTransform _scaleTransform;
    
    // Static event to notify all icons when one is hovered
    private static event EventHandler<DosiUserProfileIcon?>? GlobalHoverChanged;
    private static DosiUserProfileIcon? _currentlyHoveredIcon;

    public static readonly StyledProperty<string> UsernameProperty =
        AvaloniaProperty.Register<DosiUserProfileIcon, string>(nameof(Username), "User");

    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<DosiUserProfileIcon, double>(nameof(Size), 48);

    public static readonly StyledProperty<Color> AccentColorProperty =
        AvaloniaProperty.Register<DosiUserProfileIcon, Color>(nameof(AccentColor));

    public static readonly StyledProperty<bool> ShowBorderProperty =
        AvaloniaProperty.Register<DosiUserProfileIcon, bool>(nameof(ShowBorder), defaultValue: true);

    public static readonly StyledProperty<bool> IsInteractiveProperty =
        AvaloniaProperty.Register<DosiUserProfileIcon, bool>(nameof(IsInteractive), defaultValue: true);

    public static readonly StyledProperty<bool> ShowUsernameLabelProperty =
        AvaloniaProperty.Register<DosiUserProfileIcon, bool>(nameof(ShowUsernameLabel));

    public string Username
    {
        get => GetValue(UsernameProperty);
        set => SetValue(UsernameProperty, value);
    }

    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public Color AccentColor
    {
        get => GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    public bool ShowBorder
    {
        get => GetValue(ShowBorderProperty);
        set => SetValue(ShowBorderProperty, value);
    }

    public bool IsInteractive
    {
        get => GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    public bool ShowUsernameLabel
    {
        get => GetValue(ShowUsernameLabelProperty);
        set => SetValue(ShowUsernameLabelProperty, value);
    }

    public event EventHandler? Clicked;

    public DosiUserProfileIcon()
    {
        // Set default accent color from theme
        AccentColor = AccentManager.Instance.CurrentTheme.Primary;

        // Listen for theme changes
        AccentManager.Instance.ThemeChanged += (_, args) =>
        {
            // Only update if using default (not custom set)
            if (AccentColor == AccentManager.Instance.CurrentTheme.Primary)
            {
                AccentColor = args.Theme.Primary;
            }
        };

        Width = Size;
        Height = Size;

        UpdateSizeForLabel();

        // Set up scale transform for smooth hover animation
        _scaleTransform = new ScaleTransform(1, 1);
        RenderTransform = _scaleTransform;
        RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

        // Add smooth transitions to the ScaleTransform
        _scaleTransform.Transitions = new Transitions
        {
            new DoubleTransition
            {
                Property = ScaleTransform.ScaleXProperty,
                Duration = TimeSpan.FromMilliseconds(150),
                Easing = new Avalonia.Animation.Easings.CubicEaseOut()
            },
            new DoubleTransition
            {
                Property = ScaleTransform.ScaleYProperty,
                Duration = TimeSpan.FromMilliseconds(150),
                Easing = new Avalonia.Animation.Easings.CubicEaseOut()
            }
        };
        
        // Subscribe to global hover events
        GlobalHoverChanged += OnGlobalHoverChanged;
    }

    private void OnGlobalHoverChanged(object? sender, DosiUserProfileIcon? hoveredIcon)
    {
        if (!IsInteractive) return;
        
        if (hoveredIcon == null)
        {
            // No icon is hovered, restore to normal
            if (!_isHovered && !_isPressed)
            {
                _scaleTransform.ScaleX = 1.0;
                _scaleTransform.ScaleY = 1.0;
            }
        }
        else if (hoveredIcon != this)
        {
            // Another icon is hovered, shrink this one
            if (!_isPressed)
            {
                _scaleTransform.ScaleX = 0.85;
                _scaleTransform.ScaleY = 0.85;
            }
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        GlobalHoverChanged -= OnGlobalHoverChanged;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SizeProperty)
        {
            UpdateSizeForLabel();
            InvalidateVisual();
        }
        else if (change.Property == UsernameProperty || 
                 change.Property == AccentColorProperty ||
                 change.Property == ShowBorderProperty)
        {
            InvalidateVisual();
        }
        else if (change.Property == ShowUsernameLabelProperty)
        {
            UpdateSizeForLabel();
            InvalidateVisual();
        }
    }

    private void UpdateSizeForLabel()
    {
        Width = Size;
        if (ShowUsernameLabel)
        {
            // Add extra height for username label (icon spacing + text height)
            Height = Size + 8 + (Size * 0.15);
        }
        else
        {
            Height = Size;
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        if (IsInteractive)
        {
            _isHovered = true;
            _currentlyHoveredIcon = this;
            _scaleTransform.ScaleX = 1.1;
            _scaleTransform.ScaleY = 1.1;
            InvalidateVisual();
            
            // Notify all other icons
            GlobalHoverChanged?.Invoke(this, this);
        }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (IsInteractive)
        {
            _isHovered = false;
            _isPressed = false;
            
            if (_currentlyHoveredIcon == this)
            {
                _currentlyHoveredIcon = null;
            }
            
            _scaleTransform.ScaleX = 1.0;
            _scaleTransform.ScaleY = 1.0;
            InvalidateVisual();
            
            // Notify all other icons that nothing is hovered
            GlobalHoverChanged?.Invoke(this, null);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (IsInteractive)
        {
            _isPressed = true;
            _scaleTransform.ScaleX = 0.95;
            _scaleTransform.ScaleY = 0.95;
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (IsInteractive && _isPressed)
        {
            _isPressed = false;
            _scaleTransform.ScaleX = _isHovered ? 1.1 : 1.0;
            _scaleTransform.ScaleY = _isHovered ? 1.1 : 1.0;
            InvalidateVisual();
            Clicked?.Invoke(this, EventArgs.Empty);
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var center = new Point(Size / 2, Size / 2);
        var radius = Size / 2;

        // Create gradient background
        var gradientBrush = new RadialGradientBrush
        {
            Center = new RelativePoint(0.3, 0.3, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.3, 0.3, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop 
                { 
                    Color = Color.FromRgb(
                        (byte)Math.Min(255, AccentColor.R + 60),
                        (byte)Math.Min(255, AccentColor.G + 60),
                        (byte)Math.Min(255, AccentColor.B + 60)
                    ), 
                    Offset = 0.0 
                },
                new GradientStop { Color = AccentColor, Offset = 0.6 },
                new GradientStop 
                { 
                    Color = Color.FromRgb(
                        (byte)Math.Max(0, AccentColor.R - 30),
                        (byte)Math.Max(0, AccentColor.G - 30),
                        (byte)Math.Max(0, AccentColor.B - 30)
                    ), 
                    Offset = 1.0 
                }
            }
        };

        // Draw shadow
        if (!_isPressed)
        {
            var shadowColor = Color.FromArgb(60, 0, 0, 0);
            var shadowBrush = new SolidColorBrush(shadowColor);
            context.DrawEllipse(
                shadowBrush,
                null,
                new Point(center.X + 2, center.Y + 3),
                radius,
                radius
            );
        }

        // Draw main circle
        context.DrawEllipse(
            gradientBrush,
            null,
            center,
            radius,
            radius
        );

        // Draw border
        if (ShowBorder)
        {
            var borderColor = Color.FromArgb(80, 255, 255, 255);
            var borderPen = new Pen(new SolidColorBrush(borderColor), 2);
            context.DrawEllipse(
                null,
                borderPen,
                center,
                radius - 1,
                radius - 1
            );
        }

        // Draw inner glow/shine
        var shineGradient = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.3, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.0, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop { Color = Color.FromArgb(80, 255, 255, 255), Offset = 0.0 },
                new GradientStop { Color = Color.FromArgb(0, 255, 255, 255), Offset = 1.0 }
            }
        };

        context.DrawEllipse(
            shineGradient,
            null,
            new Point(center.X, center.Y - radius * 0.15),
            radius * 0.8,
            radius * 0.5
        );

        // Draw initials
        var initials = GetInitials(Username);
        var fontSize = Size * 0.4;
        
        var formattedText = new FormattedText(
            initials,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, weight: FontWeight.SemiBold),
            fontSize,
            Brushes.White
        );

        // Draw text shadow
        var textShadowBrush = new SolidColorBrush(Color.FromArgb(60, 0, 0, 0));
        var shadowText = new FormattedText(
            initials,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, weight: FontWeight.SemiBold),
            fontSize,
            textShadowBrush
        );

        var textX = center.X - formattedText.Width / 2;
        var textY = center.Y - formattedText.Height / 2;

        context.DrawText(shadowText, new Point(textX + 1, textY + 1));
        context.DrawText(formattedText, new Point(textX, textY));

        // Draw username label below icon if enabled
        if (ShowUsernameLabel)
        {
            var labelFontSize = Size * 0.12;
            var labelText = new FormattedText(
                Username,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default),
                labelFontSize,
                Brushes.White
            );

            var labelX = center.X - labelText.Width / 2;
            var labelY = Size + 8;

            // Draw label shadow
            var labelShadowText = new FormattedText(
                Username,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default),
                labelFontSize,
                new SolidColorBrush(Color.FromArgb(80, 0, 0, 0))
            );
            context.DrawText(labelShadowText, new Point(labelX + 1, labelY + 1));
            context.DrawText(labelText, new Point(labelX, labelY));
        }
    }

    private static string GetInitials(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return "?";

        var parts = username.Split(new[] { ' ', '_', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
        
        if (parts.Length >= 2)
        {
            // First letter of first two words
            return $"{char.ToUpper(parts[0][0])}{char.ToUpper(parts[1][0])}";
        }
        else if (parts.Length == 1 && parts[0].Length >= 2)
        {
            // First two letters of single word
            return $"{char.ToUpper(parts[0][0])}{char.ToUpper(parts[0][1])}";
        }
        else if (parts.Length == 1)
        {
            // Single letter
            return char.ToUpper(parts[0][0]).ToString();
        }

        return "?";
    }

    public void SetFromUser(User user)
    {
        Username = user.Username;
        
        // Try to get accent color from theme name first, then fall back to hex parsing
        if (!string.IsNullOrWhiteSpace(user.ProfileAccent))
        {
            // First, try to get theme by name from AccentManager
            var theme = AccentManager.Instance.GetTheme(user.ProfileAccent);
            if (theme != null)
            {
                AccentColor = theme.Primary;
            }
            // Fall back to parsing as hex color for backwards compatibility
            else if (Color.TryParse(user.ProfileAccent, out var color))
            {
                AccentColor = color;
            }
        }
    }
}