using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using System.Text;
using DOSI.Core.Accent;

namespace DOSI.Core.Controls;

public class DosiTextBox : Control
{
    private StringBuilder _text = new();
    private int _cursorPosition;
    private int _selectionStart = -1;
    private int _selectionEnd = -1;
    private bool _isFocused;
    private bool _cursorVisible = true;
    private DispatcherTimer? _cursorBlinkTimer;
    private double _scrollOffset;
    
    // Styling constants
    private const double Padding = 8;
    private const double BorderThickness = 1;
    private const double CornerRadius = 4;
    private const double FontSize = 14;
    
    // Styled Properties
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<DosiTextBox, string>(nameof(Text), string.Empty);
    
    public static readonly StyledProperty<string> PlaceholderProperty =
        AvaloniaProperty.Register<DosiTextBox, string>(nameof(Placeholder), string.Empty);
    
    public static readonly StyledProperty<IBrush> BackgroundProperty =
        AvaloniaProperty.Register<DosiTextBox, IBrush>(nameof(Background), Brushes.White);
    
    public static readonly StyledProperty<IBrush> ForegroundProperty =
        AvaloniaProperty.Register<DosiTextBox, IBrush>(nameof(Foreground), Brushes.Black);
    
    public static readonly StyledProperty<IBrush> BorderBrushProperty =
        AvaloniaProperty.Register<DosiTextBox, IBrush>(nameof(BorderBrush), 
            new SolidColorBrush(Color.FromRgb(180, 180, 180)));
    
    public static readonly StyledProperty<IBrush> FocusBorderBrushProperty =
        AvaloniaProperty.Register<DosiTextBox, IBrush>(nameof(FocusBorderBrush),
            new SolidColorBrush(Color.FromRgb(0, 120, 215)));
    
    public static readonly StyledProperty<IBrush> SelectionBrushProperty =
        AvaloniaProperty.Register<DosiTextBox, IBrush>(nameof(SelectionBrush),
            new SolidColorBrush(Color.FromArgb(100, 0, 120, 215)));
    
    public static readonly StyledProperty<IBrush> PlaceholderBrushProperty =
        AvaloniaProperty.Register<DosiTextBox, IBrush>(nameof(PlaceholderBrush),
            new SolidColorBrush(Color.FromRgb(160, 160, 160)));
    
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<DosiTextBox, bool>(nameof(IsReadOnly));
    
    public static readonly StyledProperty<int> MaxLengthProperty =
        AvaloniaProperty.Register<DosiTextBox, int>(nameof(MaxLength));
    
    public static readonly StyledProperty<char> PasswordCharProperty =
        AvaloniaProperty.Register<DosiTextBox, char>(nameof(PasswordChar));

    public string Text
    {
        get => GetValue(TextProperty);
        set
        {
            SetValue(TextProperty, value);
            _text.Clear();
            _text.Append(value);
            _cursorPosition = Math.Min(_cursorPosition, _text.Length);
            ClearSelection();
            InvalidateVisual();
        }
    }
    
    public string Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }
    
    public IBrush Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }
    
    public IBrush Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }
    
    public IBrush BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }
    
    public IBrush FocusBorderBrush
    {
        get => GetValue(FocusBorderBrushProperty);
        set => SetValue(FocusBorderBrushProperty, value);
    }
    
    public IBrush SelectionBrush
    {
        get => GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }
    
    public IBrush PlaceholderBrush
    {
        get => GetValue(PlaceholderBrushProperty);
        set => SetValue(PlaceholderBrushProperty, value);
    }
    
    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }
    
    public int MaxLength
    {
        get => GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
    }
    
    public char PasswordChar
    {
        get => GetValue(PasswordCharProperty);
        set => SetValue(PasswordCharProperty, value);
    }
    
    public event EventHandler<string>? TextChanged;

    public DosiTextBox()
    {
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.Ibeam);
        Height = 32;
        MinWidth = 100;
        
        // Set initial accent-based colors
        UpdateAccentColors(AccentManager.Instance.CurrentTheme);
        
        // Listen for theme changes
        AccentManager.Instance.ThemeChanged += (_, e) =>
        {
            UpdateAccentColors(e.Theme);
            InvalidateVisual();
        };
        
        // Set up cursor blink timer
        _cursorBlinkTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(530)
        };
        _cursorBlinkTimer.Tick += (_, _) =>
        {
            if (_isFocused)
            {
                _cursorVisible = !_cursorVisible;
                InvalidateVisual();
            }
        };
        
        // Stop timer when detached from visual tree (e.g., when parent window closes)
        this.DetachedFromVisualTree += (_, _) =>
        {
            _cursorBlinkTimer?.Stop();
            _isFocused = false;
        };
    }
    
    private Color _currentFocusBorderColor;
    private Color _currentSelectionColor;
    
    private void UpdateAccentColors(AccentTheme theme)
    {
        // Calculate target colors
        var targetFocusBorderColor = theme.Light;
        var targetSelectionColor = Color.FromArgb(100, theme.Primary.R, theme.Primary.G, theme.Primary.B);
        
        // Animate to new colors
        AnimateAccentColorTransition(targetFocusBorderColor, targetSelectionColor);
    }
    
    private async void AnimateAccentColorTransition(Color targetFocusBorder, Color targetSelection)
    {
        // Get current colors (or use defaults if not set)
        var startFocusBorder = _currentFocusBorderColor.A == 0 
            ? Color.FromRgb(0, 120, 215) // Default blue
            : _currentFocusBorderColor;
        var startSelection = _currentSelectionColor.A == 0 
            ? Color.FromArgb(100, 0, 120, 215) 
            : _currentSelectionColor;
        
        var duration = 400.0;
        var startTime = DateTime.Now;
        
        while ((DateTime.Now - startTime).TotalMilliseconds < duration)
        {
            var progress = Math.Min(1.0, (DateTime.Now - startTime).TotalMilliseconds / duration);
            var easedProgress = 1 - Math.Pow(1 - progress, 3); // Cubic ease out
            
            _currentFocusBorderColor = InterpolateColor(startFocusBorder, targetFocusBorder, easedProgress);
            _currentSelectionColor = InterpolateColorWithAlpha(startSelection, targetSelection, easedProgress);
            
            FocusBorderBrush = new SolidColorBrush(_currentFocusBorderColor);
            SelectionBrush = new SolidColorBrush(_currentSelectionColor);
            
            InvalidateVisual();
            await Task.Delay(16);
        }
        
        // Ensure final values
        _currentFocusBorderColor = targetFocusBorder;
        _currentSelectionColor = targetSelection;
        FocusBorderBrush = new SolidColorBrush(_currentFocusBorderColor);
        SelectionBrush = new SolidColorBrush(_currentSelectionColor);
        InvalidateVisual();
    }
    
    private static Color InterpolateColor(Color from, Color to, double progress)
    {
        return Color.FromRgb(
            (byte)(from.R + (to.R - from.R) * progress),
            (byte)(from.G + (to.G - from.G) * progress),
            (byte)(from.B + (to.B - from.B) * progress)
        );
    }
    
    private static Color InterpolateColorWithAlpha(Color from, Color to, double progress)
    {
        return Color.FromArgb(
            (byte)(from.A + (to.A - from.A) * progress),
            (byte)(from.R + (to.R - from.R) * progress),
            (byte)(from.G + (to.G - from.G) * progress),
            (byte)(from.B + (to.B - from.B) * progress)
        );
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        _isFocused = true;
        _cursorVisible = true;
        _cursorBlinkTimer?.Start();
        InvalidateVisual();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        _isFocused = false;
        _cursorBlinkTimer?.Stop();
        ClearSelection();
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        
        // Find parent DosiWindow and bring it to focus first
        Windowing.DosiWindow? parentWindow = null;
        var parent = this.Parent;
        while (parent != null)
        {
            if (parent is Windowing.DosiWindow dosiWindow)
            {
                parentWindow = dosiWindow;
                break;
            }
            parent = (parent as Control)?.Parent;
        }
        
        if (parentWindow != null)
        {
            // Check if we're switching windows
            var previousFocusedWindow = Windowing.WindowManager.Instance.FocusedWindow;
            var wasDifferentWindow = previousFocusedWindow?.WindowId != parentWindow.WindowId;
            
            // Set focus on the parent window
            Windowing.WindowManager.Instance.SetFocus(parentWindow.WindowId);
            
            // If switching windows, focus the parent window to trigger OnLostFocus on previous control
            if (wasDifferentWindow)
            {
                parentWindow.Focus();
            }
        }
        
        // Now focus this textbox
        Focus();
        
        var point = e.GetPosition(this);
        var clickPosition = GetCharacterIndexFromPoint(point);
        
        if (e.ClickCount == 2)
        {
            // Double-click: select word
            SelectWord(clickPosition);
        }
        else if (e.ClickCount == 3)
        {
            // Triple-click: select all
            SelectAll();
        }
        else
        {
            // Single click: position cursor
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) && _selectionStart >= 0)
            {
                // Extend selection
                _selectionEnd = clickPosition;
            }
            else
            {
                _cursorPosition = clickPosition;
                _selectionStart = clickPosition;
                _selectionEnd = clickPosition;
            }
        }
        
        e.Pointer.Capture(this);
        e.Handled = true;
        ResetCursorBlink();
        InvalidateVisual();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var point = e.GetPosition(this);
            var position = GetCharacterIndexFromPoint(point);
            
            _cursorPosition = position;
            _selectionEnd = position;
            
            EnsureCursorVisible();
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        e.Pointer.Capture(null);
        
        // Normalize selection
        if (_selectionStart == _selectionEnd)
        {
            ClearSelection();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        if (e.Handled) return;
        
        // For Tab key, mark as handled but let parent DosiWindow do the actual focus cycling
        // This prevents Avalonia's default tab navigation
        if (e.Key == Key.Tab)
        {
            e.Handled = true;
            // The DosiWindow's KeyDown handler (with handledEventsToo: true) will handle the actual cycling
            return;
        }
        
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        
        switch (e.Key)
        {
            case Key.Left:
                MoveCursor(-1, ctrl, shift);
                e.Handled = true;
                break;
                
            case Key.Right:
                MoveCursor(1, ctrl, shift);
                e.Handled = true;
                break;
                
            case Key.Home:
                if (shift)
                    ExtendSelection(0);
                else
                {
                    _cursorPosition = 0;
                    ClearSelection();
                }
                e.Handled = true;
                break;
                
            case Key.End:
                if (shift)
                    ExtendSelection(_text.Length);
                else
                {
                    _cursorPosition = _text.Length;
                    ClearSelection();
                }
                e.Handled = true;
                break;
                
            case Key.Back:
                if (!IsReadOnly)
                    HandleBackspace(ctrl);
                e.Handled = true;
                break;
                
            case Key.Delete:
                if (!IsReadOnly)
                    HandleDelete(ctrl);
                e.Handled = true;
                break;
                
            case Key.A:
                if (ctrl)
                {
                    SelectAll();
                    e.Handled = true;
                }
                break;
                
            case Key.C:
                if (ctrl)
                {
                    CopyToClipboard();
                    e.Handled = true;
                }
                break;
                
            case Key.X:
                if (ctrl && !IsReadOnly)
                {
                    CutToClipboard();
                    e.Handled = true;
                }
                break;
                
            case Key.V:
                if (ctrl && !IsReadOnly)
                {
                    PasteFromClipboard();
                    e.Handled = true;
                }
                break;
        }
        
        ResetCursorBlink();
        EnsureCursorVisible();
        InvalidateVisual();
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        
        if (IsReadOnly || string.IsNullOrEmpty(e.Text)) return;
        
        // Delete selected text first
        DeleteSelection();
        
        // Check max length
        if (MaxLength > 0 && _text.Length + e.Text.Length > MaxLength)
        {
            var allowedLength = MaxLength - _text.Length;
            if (allowedLength <= 0) return;
            e = new TextInputEventArgs { Text = e.Text.Substring(0, allowedLength) };
        }
        
        // Insert text
        _text.Insert(_cursorPosition, e.Text);
        _cursorPosition += e.Text.Length;
        
        OnTextChanged();
        ResetCursorBlink();
        EnsureCursorVisible();
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(0, 0, Bounds.Width, Bounds.Height);
        
        // Draw background
        var backgroundRect = new RoundedRect(bounds, CornerRadius);
        context.DrawRectangle(Background, null, backgroundRect);
        
        // Draw border
        var borderBrush = _isFocused ? FocusBorderBrush : BorderBrush;
        var borderPen = new Pen(borderBrush, BorderThickness);
        context.DrawRectangle(null, borderPen, backgroundRect);
        
        // Calculate text area
        var textAreaLeft = Padding;
        var textAreaWidth = bounds.Width - Padding * 2;
        
        // Create clipping region for text
        using (context.PushClip(new Rect(textAreaLeft, 0, textAreaWidth, bounds.Height)))
        {
            var displayText = GetDisplayText();
            
            if (string.IsNullOrEmpty(displayText) && !string.IsNullOrEmpty(Placeholder) && !_isFocused)
            {
                // Draw placeholder
                var placeholderFormattedText = CreateFormattedText(Placeholder, PlaceholderBrush);
                var textAreaTop = (bounds.Height - placeholderFormattedText.Height) / 2;
                context.DrawText(placeholderFormattedText, 
                    new Point(textAreaLeft, textAreaTop));
            }
            else if (!string.IsNullOrEmpty(displayText))
            {
                // Create formatted text to get actual height
                var formattedText = CreateFormattedText(displayText, Foreground);
                var textAreaTop = (bounds.Height - formattedText.Height) / 2;
                
                // Draw selection background
                if (HasSelection)
                {
                    var selStart = Math.Min(_selectionStart, _selectionEnd);
                    var selEnd = Math.Max(_selectionStart, _selectionEnd);
                    
                    var startX = MeasureTextWidth(displayText.Substring(0, selStart)) - _scrollOffset;
                    var endX = MeasureTextWidth(displayText.Substring(0, selEnd)) - _scrollOffset;
                    
                    var selectionRect = new Rect(
                        textAreaLeft + startX,
                        2,
                        endX - startX,
                        bounds.Height - 4);
                    
                    context.DrawRectangle(SelectionBrush, null, selectionRect);
                }
                
                // Draw text
                context.DrawText(formattedText, 
                    new Point(textAreaLeft - _scrollOffset, textAreaTop));
                
                // Draw cursor (inside the text block so it uses same textAreaTop)
                if (_isFocused && _cursorVisible)
                {
                    var cursorX = textAreaLeft + MeasureTextWidth(GetDisplayText().Substring(0, _cursorPosition)) - _scrollOffset;
                    var cursorPen = new Pen(Foreground, 1.5);
                    var cursorTop = textAreaTop;
                    var cursorBottom = textAreaTop + formattedText.Height;
                    context.DrawLine(cursorPen,
                        new Point(cursorX, cursorTop),
                        new Point(cursorX, cursorBottom));
                }
            }
            else
            {
                // Draw cursor when there's no text
                if (_isFocused && _cursorVisible)
                {
                    var tempText = CreateFormattedText("I", Foreground); // Use a character to get proper height
                    var textAreaTop = (bounds.Height - tempText.Height) / 2;
                    var cursorX = textAreaLeft - _scrollOffset;
                    var cursorPen = new Pen(Foreground, 1.5);
                    context.DrawLine(cursorPen,
                        new Point(cursorX, textAreaTop),
                        new Point(cursorX, textAreaTop + tempText.Height));
                }
            }
        }
    }

    private FormattedText CreateFormattedText(string text, IBrush brush)
    {
        return new FormattedText(
            text,
            global::System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default),
            FontSize,
            brush);
    }

    private double MeasureTextWidth(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        
        var displayText = PasswordChar != '\0' 
            ? new string(PasswordChar, text.Length) 
            : text;
            
        var formattedText = CreateFormattedText(displayText, Foreground);
        
        // Use WidthIncludingTrailingWhitespace to include trailing spaces
        return formattedText.WidthIncludingTrailingWhitespace;
    }

    private string GetDisplayText()
    {
        var text = _text.ToString();
        if (PasswordChar != '\0')
            return new string(PasswordChar, text.Length);
        return text;
    }

    private int GetCharacterIndexFromPoint(Point point)
    {
        var displayText = GetDisplayText();
        if (string.IsNullOrEmpty(displayText)) return 0;
        
        var x = point.X - Padding + _scrollOffset;
        
        for (int i = 0; i <= displayText.Length; i++)
        {
            var width = MeasureTextWidth(displayText.Substring(0, i));
            if (width >= x)
            {
                // Check if closer to previous character
                if (i > 0)
                {
                    var prevWidth = MeasureTextWidth(displayText.Substring(0, i - 1));
                    if (x - prevWidth < width - x)
                        return i - 1;
                }
                return i;
            }
        }
        
        return displayText.Length;
    }

    private void MoveCursor(int direction, bool wordMode, bool extendSelection)
    {
        int newPosition;
        
        if (wordMode)
        {
            newPosition = FindWordBoundary(_cursorPosition, direction);
        }
        else
        {
            newPosition = _cursorPosition + direction;
        }
        
        newPosition = Math.Clamp(newPosition, 0, _text.Length);
        
        if (extendSelection)
        {
            ExtendSelection(newPosition);
        }
        else
        {
            if (HasSelection && !extendSelection)
            {
                // Move to selection edge
                newPosition = direction < 0 
                    ? Math.Min(_selectionStart, _selectionEnd)
                    : Math.Max(_selectionStart, _selectionEnd);
            }
            _cursorPosition = newPosition;
            ClearSelection();
        }
        
        _cursorPosition = newPosition;
    }

    private int FindWordBoundary(int position, int direction)
    {
        var text = _text.ToString();
        
        if (direction < 0)
        {
            if (position <= 0) return 0;
            position--;
            
            // Skip whitespace
            while (position > 0 && char.IsWhiteSpace(text[position]))
                position--;
            
            // Find word start
            while (position > 0 && !char.IsWhiteSpace(text[position - 1]))
                position--;
        }
        else
        {
            if (position >= text.Length) return text.Length;
            
            // Skip current word
            while (position < text.Length && !char.IsWhiteSpace(text[position]))
                position++;
            
            // Skip whitespace
            while (position < text.Length && char.IsWhiteSpace(text[position]))
                position++;
        }
        
        return position;
    }

    private void ExtendSelection(int newPosition)
    {
        if (_selectionStart < 0)
            _selectionStart = _cursorPosition;
        
        _selectionEnd = newPosition;
        _cursorPosition = newPosition;
    }

    private void SelectWord(int position)
    {
        var text = _text.ToString();
        if (string.IsNullOrEmpty(text)) return;
        
        position = Math.Clamp(position, 0, text.Length - 1);
        
        // Find word boundaries
        int start = position;
        int end = position;
        
        while (start > 0 && !char.IsWhiteSpace(text[start - 1]))
            start--;
        
        while (end < text.Length && !char.IsWhiteSpace(text[end]))
            end++;
        
        _selectionStart = start;
        _selectionEnd = end;
        _cursorPosition = end;
    }

    public void SelectAll()
    {
        _selectionStart = 0;
        _selectionEnd = _text.Length;
        _cursorPosition = _text.Length;
        InvalidateVisual();
    }

    private void ClearSelection()
    {
        _selectionStart = -1;
        _selectionEnd = -1;
    }

    private bool HasSelection => _selectionStart >= 0 && _selectionStart != _selectionEnd;

    private void DeleteSelection()
    {
        if (!HasSelection) return;
        
        var start = Math.Min(_selectionStart, _selectionEnd);
        var end = Math.Max(_selectionStart, _selectionEnd);
        
        _text.Remove(start, end - start);
        _cursorPosition = start;
        ClearSelection();
        OnTextChanged();
    }

    private void HandleBackspace(bool wordMode)
    {
        if (HasSelection)
        {
            DeleteSelection();
            return;
        }
        
        if (_cursorPosition <= 0) return;
        
        if (wordMode)
        {
            var newPos = FindWordBoundary(_cursorPosition, -1);
            _text.Remove(newPos, _cursorPosition - newPos);
            _cursorPosition = newPos;
        }
        else
        {
            _text.Remove(_cursorPosition - 1, 1);
            _cursorPosition--;
        }
        
        OnTextChanged();
    }

    private void HandleDelete(bool wordMode)
    {
        if (HasSelection)
        {
            DeleteSelection();
            return;
        }
        
        if (_cursorPosition >= _text.Length) return;
        
        if (wordMode)
        {
            var newPos = FindWordBoundary(_cursorPosition, 1);
            _text.Remove(_cursorPosition, newPos - _cursorPosition);
        }
        else
        {
            _text.Remove(_cursorPosition, 1);
        }
        
        OnTextChanged();
    }

    private async void CopyToClipboard()
    {
        if (!HasSelection) return;
        
        var start = Math.Min(_selectionStart, _selectionEnd);
        var end = Math.Max(_selectionStart, _selectionEnd);
        var selectedText = _text.ToString().Substring(start, end - start);
        
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard != null)
        {
            await clipboard.SetTextAsync(selectedText);
        }
    }

    private async void CutToClipboard()
    {
        if (!HasSelection) return;
        
        await CopyToClipboardAsync();
        DeleteSelection();
        InvalidateVisual();
    }

    private async Task CopyToClipboardAsync()
    {
        if (!HasSelection) return;
        
        var start = Math.Min(_selectionStart, _selectionEnd);
        var end = Math.Max(_selectionStart, _selectionEnd);
        var selectedText = _text.ToString().Substring(start, end - start);
        
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard != null)
        {
            await clipboard.SetTextAsync(selectedText);
        }
    }

    private async void PasteFromClipboard()
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard == null) return;
        
        var text = await clipboard.TryGetTextAsync();
        if (string.IsNullOrEmpty(text)) return;
        
        DeleteSelection();
        
        // Check max length
        if (MaxLength > 0)
        {
            var allowedLength = MaxLength - _text.Length;
            if (allowedLength <= 0) return;
            if (text.Length > allowedLength)
                text = text.Substring(0, allowedLength);
        }
        
        _text.Insert(_cursorPosition, text);
        _cursorPosition += text.Length;
        
        OnTextChanged();
        EnsureCursorVisible();
        InvalidateVisual();
    }

    private void ResetCursorBlink()
    {
        _cursorVisible = true;
        _cursorBlinkTimer?.Stop();
        _cursorBlinkTimer?.Start();
    }

    private void EnsureCursorVisible()
    {
        var cursorX = MeasureTextWidth(GetDisplayText().Substring(0, _cursorPosition));
        var textAreaWidth = Bounds.Width - Padding * 2;
        
        if (cursorX - _scrollOffset > textAreaWidth - 5)
        {
            _scrollOffset = cursorX - textAreaWidth + 10;
        }
        else if (cursorX - _scrollOffset < 0)
        {
            _scrollOffset = Math.Max(0, cursorX - 10);
        }
    }

    private void OnTextChanged()
    {
        SetValue(TextProperty, _text.ToString());
        TextChanged?.Invoke(this, _text.ToString());
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? MinWidth : availableSize.Width;
        var height = double.IsInfinity(availableSize.Height) ? Height : Math.Min(Height, availableSize.Height);
        return new Size(width, height);
    }
}