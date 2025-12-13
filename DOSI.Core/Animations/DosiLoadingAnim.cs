using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using DOSI.Core.Accent;

namespace DOSI.Core.Animations;

public class DosiLoadingAnim : Control
{
    private readonly DispatcherTimer _animationTimer;
    private double _rotationAngle;
    
    // Configuration
    private const double AnimationSpeed = 4.0;

    public static readonly StyledProperty<IBrush> PrimaryBrushProperty =
        AvaloniaProperty.Register<DosiLoadingAnim, IBrush>(nameof(PrimaryBrush));

    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<DosiLoadingAnim, double>(nameof(Size), 48);

    public static readonly StyledProperty<bool> IsActiveProperty =
        AvaloniaProperty.Register<DosiLoadingAnim, bool>(nameof(IsActive), true);

    public static readonly StyledProperty<string> LoadingTextProperty =
        AvaloniaProperty.Register<DosiLoadingAnim, string>(nameof(LoadingText), string.Empty);

    public IBrush PrimaryBrush
    {
        get => GetValue(PrimaryBrushProperty);
        set => SetValue(PrimaryBrushProperty, value);
    }

    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public bool IsActive
    {
        get => GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public string LoadingText
    {
        get => GetValue(LoadingTextProperty);
        set => SetValue(LoadingTextProperty, value);
    }

    public DosiLoadingAnim()
    {
        // Use accent color as default
        var theme = AccentManager.Instance.CurrentTheme;
        PrimaryBrush = new SolidColorBrush(theme.Primary);

        // Listen for theme changes
        AccentManager.Instance.ThemeChanged += (_, args) =>
        {
            PrimaryBrush = new SolidColorBrush(args.Theme.Primary);
        };

        Width = Size;
        Height = Size;

        _animationTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16) // ~60fps
        };
        _animationTimer.Tick += OnAnimationTick;

        // Start animation when control is attached
        AttachedToVisualTree += (_, _) =>
        {
            if (IsActive)
                _animationTimer.Start();
        };

        DetachedFromVisualTree += (_, _) =>
        {
            _animationTimer.Stop();
        };
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsActiveProperty)
        {
            if (IsActive)
                _animationTimer.Start();
            else
                _animationTimer.Stop();
        }
        else if (change.Property == SizeProperty)
        {
            Width = Size;
            Height = Size;
            InvalidateVisual();
        }
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        _rotationAngle += AnimationSpeed;
        if (_rotationAngle >= 360)
            _rotationAngle -= 360;

        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bounds = Bounds;
        var centerX = bounds.Width / 2;
        var centerY = bounds.Height / 2;
        var radius = Math.Min(centerX, centerY) - 4;
        var strokeWidth = Math.Max(2, radius * 0.12);

        // Get primary color
        Color primaryColor;
        if (PrimaryBrush is SolidColorBrush solidBrush)
        {
            primaryColor = solidBrush.Color;
        }
        else
        {
            primaryColor = Color.FromRgb(255, 255, 255);
        }

        // Draw background track (subtle)
        var trackColor = Color.FromArgb(30, 255, 255, 255);
        var trackPen = new Pen(new SolidColorBrush(trackColor), strokeWidth);
        context.DrawEllipse(null, trackPen, new Point(centerX, centerY), radius, radius);

        // Draw spinning arc
        var arcGeometry = CreateArcGeometry(centerX, centerY, radius, _rotationAngle, 90);
        var arcPen = new Pen(new SolidColorBrush(primaryColor), strokeWidth, lineCap: PenLineCap.Round);
        context.DrawGeometry(null, arcPen, arcGeometry);

        // Draw loading text if provided
        if (!string.IsNullOrEmpty(LoadingText))
        {
            var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Light);
            var fontSize = Math.Max(10, Size * 0.18);
            var textBrush = new SolidColorBrush(Color.FromArgb(180, 255, 255, 255));
            
            var formattedText = new FormattedText(
                LoadingText,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                fontSize,
                textBrush
            );
            
            var textX = centerX - formattedText.Width / 2;
            var textY = centerY + radius + 12;
            
            context.DrawText(formattedText, new Point(textX, textY));
        }
    }

    private static StreamGeometry CreateArcGeometry(double centerX, double centerY, double radius, double startAngle, double sweepAngle)
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            var startRad = startAngle * Math.PI / 180.0;
            var endRad = (startAngle + sweepAngle) * Math.PI / 180.0;
            
            var startPoint = new Point(
                centerX + Math.Cos(startRad) * radius,
                centerY + Math.Sin(startRad) * radius
            );
            
            var endPoint = new Point(
                centerX + Math.Cos(endRad) * radius,
                centerY + Math.Sin(endRad) * radius
            );
            
            ctx.BeginFigure(startPoint, false);
            ctx.ArcTo(
                endPoint,
                new Size(radius, radius),
                0,
                sweepAngle > 180,
                SweepDirection.Clockwise
            );
        }
        return geometry;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var textHeight = string.IsNullOrEmpty(LoadingText) ? 0 : 25;
        return new Size(Size, Size + textHeight);
    }
}