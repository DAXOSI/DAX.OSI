using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using DOSI.Core.Accent;
using DOSI.Core.Users;

namespace DOSI.Core.Terminal;

public class TerminalLine
{
    public string Text { get; set; } = string.Empty;
    public IBrush Foreground { get; set; } = Brushes.White;
    public bool IsCommand { get; set; }
    public bool IsError { get; set; }
    public bool IsSystem { get; set; }
}

public class DosiTerminalControl : Control
{
    // Terminal state
    private readonly List<TerminalLine> _outputLines = new();
    private readonly StringBuilder _currentInput = new();
    private readonly List<string> _commandHistory = new();
    private int _historyIndex = -1;
    private int _cursorPosition;
    private double _scrollOffset;
    private double _maxScrollOffset;
    private bool _isFocused;
    private bool _cursorVisible = true;
    private DispatcherTimer? _cursorBlinkTimer;
    private DispatcherTimer? _userPollTimer;
    private string _cachedUsername = "DOSI";
    
    // Styling constants
    private const double Padding = 8;
    private const double LineHeight = 18;
    private const double FontSize = 13;
    private const string FontFamily = "Cascadia Code, Consolas, monospace";
    
    // Styled Properties
    public static readonly StyledProperty<IBrush> BackgroundBrushProperty =
        AvaloniaProperty.Register<DosiTerminalControl, IBrush>(nameof(BackgroundBrush), 
            new SolidColorBrush(Color.FromRgb(12, 12, 12)));
    
    public static readonly StyledProperty<IBrush> ForegroundBrushProperty =
        AvaloniaProperty.Register<DosiTerminalControl, IBrush>(nameof(ForegroundBrush), 
            new SolidColorBrush(Color.FromRgb(204, 204, 204)));
    
    public static readonly StyledProperty<IBrush> PromptBrushProperty =
        AvaloniaProperty.Register<DosiTerminalControl, IBrush>(nameof(PromptBrush),
            new SolidColorBrush(Color.FromRgb(87, 199, 255)));
    
    public static readonly StyledProperty<IBrush> ErrorBrushProperty =
        AvaloniaProperty.Register<DosiTerminalControl, IBrush>(nameof(ErrorBrush),
            new SolidColorBrush(Color.FromRgb(255, 85, 85)));
    
    public static readonly StyledProperty<IBrush> SystemBrushProperty =
        AvaloniaProperty.Register<DosiTerminalControl, IBrush>(nameof(SystemBrush),
            new SolidColorBrush(Color.FromRgb(152, 195, 121)));
    
    public static readonly StyledProperty<IBrush> SelectionBrushProperty =
        AvaloniaProperty.Register<DosiTerminalControl, IBrush>(nameof(SelectionBrush),
            new SolidColorBrush(Color.FromArgb(80, 87, 199, 255)));
    
    public static readonly StyledProperty<IBrush> CursorBrushProperty =
        AvaloniaProperty.Register<DosiTerminalControl, IBrush>(nameof(CursorBrush),
            new SolidColorBrush(Color.FromRgb(204, 204, 204)));
    
    public static readonly StyledProperty<string> PromptProperty =
        AvaloniaProperty.Register<DosiTerminalControl, string>(nameof(Prompt), "DOSI>");
    
    public static readonly StyledProperty<string> WorkingDirectoryProperty =
        AvaloniaProperty.Register<DosiTerminalControl, string>(nameof(WorkingDirectory), "~");
    
    public IBrush BackgroundBrush
    {
        get => GetValue(BackgroundBrushProperty);
        set => SetValue(BackgroundBrushProperty, value);
    }
    
    public IBrush ForegroundBrush
    {
        get => GetValue(ForegroundBrushProperty);
        set => SetValue(ForegroundBrushProperty, value);
    }
    
    public IBrush PromptBrush
    {
        get => GetValue(PromptBrushProperty);
        set => SetValue(PromptBrushProperty, value);
    }
    
    public IBrush ErrorBrush
    {
        get => GetValue(ErrorBrushProperty);
        set => SetValue(ErrorBrushProperty, value);
    }
    
    public IBrush SystemBrush
    {
        get => GetValue(SystemBrushProperty);
        set => SetValue(SystemBrushProperty, value);
    }
    
    public IBrush SelectionBrush
    {
        get => GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }
    
    public IBrush CursorBrush
    {
        get => GetValue(CursorBrushProperty);
        set => SetValue(CursorBrushProperty, value);
    }
    
    public string Prompt
    {
        get => GetValue(PromptProperty);
        set => SetValue(PromptProperty, value);
    }
    
    public string WorkingDirectory
    {
        get => GetValue(WorkingDirectoryProperty);
        set => SetValue(WorkingDirectoryProperty, value);
    }
    
    // Events
    public event EventHandler? CloseRequested;
    
    public DosiTerminalControl()
    {
        Focusable = true;
        ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Ibeam);
        
        // Initialize prompt based on current user
        UpdatePromptFromUser();
        
        // Set accent-based colors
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
        
        // Set up user poll timer to update prompt when user changes
        _userPollTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _userPollTimer.Tick += (_, _) => CheckAndUpdatePrompt();
        _userPollTimer.Start();
        
        // Stop timers when detached
        DetachedFromVisualTree += (_, _) =>
        {
            _cursorBlinkTimer?.Stop();
            _userPollTimer?.Stop();
            _isFocused = false;
        };
        
        // Scroll to bottom and refresh display after attached to visual tree
        AttachedToVisualTree += (_, _) =>
        {
            // Use dispatcher to ensure layout is complete
            Dispatcher.UIThread.Post(() =>
            {
                ScrollToBottom();
                InvalidateVisual();
            }, DispatcherPriority.Loaded);
        };
        
        // Add welcome message
        WriteSystemLine("DOSI Terminal v1.0");
        WriteSystemLine("Type 'help' for available commands.");
        WriteLine("");
    }
    
    private void UpdatePromptFromUser()
    {
        var username = UserManager.Instance.CurrentUser?.Username;
        _cachedUsername = string.IsNullOrWhiteSpace(username) ? "DOSI" : username;
        Prompt = $"{_cachedUsername}>";
    }
    
    private void CheckAndUpdatePrompt()
    {
        var username = UserManager.Instance.CurrentUser?.Username;
        var currentName = string.IsNullOrWhiteSpace(username) ? "DOSI" : username;
        
        if (currentName != _cachedUsername)
        {
            _cachedUsername = currentName;
            Prompt = $"{_cachedUsername}>";
            InvalidateVisual();
        }
    }
    
    private void UpdateAccentColors(AccentTheme theme)
    {
        PromptBrush = new SolidColorBrush(theme.Light);
        SelectionBrush = new SolidColorBrush(Color.FromArgb(80, theme.Primary.R, theme.Primary.G, theme.Primary.B));
    }
    
    public void WriteLine(string text, IBrush? foreground = null)
    {
        _outputLines.Add(new TerminalLine
        {
            Text = text,
            Foreground = foreground ?? ForegroundBrush
        });
        ScrollToBottom();
        InvalidateVisual();
    }
    
    public void WriteErrorLine(string text)
    {
        _outputLines.Add(new TerminalLine
        {
            Text = text,
            Foreground = ErrorBrush,
            IsError = true
        });
        ScrollToBottom();
        InvalidateVisual();
    }
    
    public void WriteSystemLine(string text)
    {
        _outputLines.Add(new TerminalLine
        {
            Text = text,
            Foreground = SystemBrush,
            IsSystem = true
        });
        ScrollToBottom();
        InvalidateVisual();
    }
    
    public void WriteCommandLine(string command)
    {
        _outputLines.Add(new TerminalLine
        {
            Text = GetFullPrompt() + command,
            Foreground = ForegroundBrush,
            IsCommand = true
        });
        InvalidateVisual();
    }
    
    public void Clear()
    {
        _outputLines.Clear();
        _scrollOffset = 0;
        InvalidateVisual();
    }
    
    public IReadOnlyList<string> GetCommandHistory()
    {
        return _commandHistory.AsReadOnly();
    }
    
    public void AddToHistory(string command)
    {
        if (!string.IsNullOrWhiteSpace(command))
        {
            _commandHistory.Add(command);
            _historyIndex = _commandHistory.Count;
        }
    }
    
    public void RequestClose()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
    
    private string GetFullPrompt()
    {
        return $"{WorkingDirectory} {Prompt} ";
    }
    
    private void ScrollToBottom()
    {
        var totalHeight = (_outputLines.Count + 1) * LineHeight + Padding * 2;
        _maxScrollOffset = Math.Max(0, totalHeight - Bounds.Height);
        _scrollOffset = _maxScrollOffset;
    }
    
    private void SubmitCommand()
    {
        var command = _currentInput.ToString();
        _currentInput.Clear();
        _cursorPosition = 0;
        
        // Add to history before executing
        AddToHistory(command);
        
        // Delegate command execution to TerminalManager
        TerminalManager.Instance.ExecuteCommand(this, command);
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
        InvalidateVisual();
    }
    
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        e.Handled = true;
    }
    
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        
        var delta = e.Delta.Y * LineHeight * 3;
        _scrollOffset = Math.Clamp(_scrollOffset - delta, 0, _maxScrollOffset);
        InvalidateVisual();
        e.Handled = true;
    }
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        if (!_isFocused) return;
        
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        
        switch (e.Key)
        {
            case Key.Enter:
                SubmitCommand();
                e.Handled = true;
                break;
                
            case Key.Back:
                if (_cursorPosition > 0)
                {
                    _currentInput.Remove(_cursorPosition - 1, 1);
                    _cursorPosition--;
                    InvalidateVisual();
                }
                e.Handled = true;
                break;
                
            case Key.Delete:
                if (_cursorPosition < _currentInput.Length)
                {
                    _currentInput.Remove(_cursorPosition, 1);
                    InvalidateVisual();
                }
                e.Handled = true;
                break;
                
            case Key.Left:
                if (_cursorPosition > 0)
                {
                    _cursorPosition--;
                    ResetCursorBlink();
                    InvalidateVisual();
                }
                e.Handled = true;
                break;
                
            case Key.Right:
                if (_cursorPosition < _currentInput.Length)
                {
                    _cursorPosition++;
                    ResetCursorBlink();
                    InvalidateVisual();
                }
                e.Handled = true;
                break;
                
            case Key.Home:
                _cursorPosition = 0;
                ResetCursorBlink();
                InvalidateVisual();
                e.Handled = true;
                break;
                
            case Key.End:
                _cursorPosition = _currentInput.Length;
                ResetCursorBlink();
                InvalidateVisual();
                e.Handled = true;
                break;
                
            case Key.Up:
                if (_commandHistory.Count > 0 && _historyIndex > 0)
                {
                    _historyIndex--;
                    _currentInput.Clear();
                    _currentInput.Append(_commandHistory[_historyIndex]);
                    _cursorPosition = _currentInput.Length;
                    InvalidateVisual();
                }
                e.Handled = true;
                break;
                
            case Key.Down:
                if (_historyIndex < _commandHistory.Count - 1)
                {
                    _historyIndex++;
                    _currentInput.Clear();
                    _currentInput.Append(_commandHistory[_historyIndex]);
                    _cursorPosition = _currentInput.Length;
                }
                else if (_historyIndex == _commandHistory.Count - 1)
                {
                    _historyIndex = _commandHistory.Count;
                    _currentInput.Clear();
                    _cursorPosition = 0;
                }
                InvalidateVisual();
                e.Handled = true;
                break;
                
            case Key.C when ctrl:
                // Ctrl+C - cancel current input
                _currentInput.Clear();
                _cursorPosition = 0;
                WriteLine("^C");
                InvalidateVisual();
                e.Handled = true;
                break;
                
            case Key.L when ctrl:
                // Ctrl+L - clear screen
                Clear();
                e.Handled = true;
                break;
                
            case Key.U when ctrl:
                // Ctrl+U - clear line before cursor
                if (_cursorPosition > 0)
                {
                    _currentInput.Remove(0, _cursorPosition);
                    _cursorPosition = 0;
                    InvalidateVisual();
                }
                e.Handled = true;
                break;
                
            case Key.K when ctrl:
                // Ctrl+K - clear line after cursor
                if (_cursorPosition < _currentInput.Length)
                {
                    _currentInput.Remove(_cursorPosition, _currentInput.Length - _cursorPosition);
                    InvalidateVisual();
                }
                e.Handled = true;
                break;
                
            case Key.Tab:
                // Tab completion could be implemented here
                e.Handled = true;
                break;
        }
    }
    
    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        
        if (!_isFocused || string.IsNullOrEmpty(e.Text)) return;
        
        // Filter out control characters
        foreach (var c in e.Text)
        {
            if (!char.IsControl(c))
            {
                _currentInput.Insert(_cursorPosition, c);
                _cursorPosition++;
            }
        }
        
        ResetCursorBlink();
        InvalidateVisual();
        e.Handled = true;
    }
    
    private void ResetCursorBlink()
    {
        _cursorVisible = true;
        _cursorBlinkTimer?.Stop();
        _cursorBlinkTimer?.Start();
    }
    
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        
        var bounds = new Rect(0, 0, Bounds.Width, Bounds.Height);
        
        // Draw background
        context.FillRectangle(BackgroundBrush, bounds);
        
        // Create clipping region
        using (context.PushClip(bounds))
        {
            var y = Padding - _scrollOffset;
            var typeface = new Typeface(FontFamily);
            
            // Draw output lines
            foreach (var line in _outputLines)
            {
                if (y + LineHeight > 0 && y < Bounds.Height)
                {
                    // For command lines, we need to render prompt and command separately
                    // to ensure consistent spacing with the input line
                    if (line.IsCommand)
                    {
                        var prompt = GetFullPrompt();
                        var command = line.Text.Length > prompt.Length ? line.Text.Substring(prompt.Length) : "";
                        
                        // Measure prompt width with underscore substitution (same as input line)
                        var promptForMeasure = prompt.Replace(' ', '_');
                        var promptMeasureText = new FormattedText(
                            promptForMeasure,
                            CultureInfo.CurrentCulture,
                            FlowDirection.LeftToRight,
                            typeface,
                            FontSize,
                            PromptBrush);
                        var promptWidth = promptMeasureText.Width;
                        
                        // Draw prompt
                        var promptFormatted = new FormattedText(
                            prompt,
                            CultureInfo.CurrentCulture,
                            FlowDirection.LeftToRight,
                            typeface,
                            FontSize,
                            PromptBrush);
                        context.DrawText(promptFormatted, new Point(Padding, y));
                        
                        // Draw command text
                        var commandFormatted = new FormattedText(
                            command,
                            CultureInfo.CurrentCulture,
                            FlowDirection.LeftToRight,
                            typeface,
                            FontSize,
                            line.Foreground);
                        context.DrawText(commandFormatted, new Point(Padding + promptWidth, y));
                    }
                    else
                    {
                        var formattedText = new FormattedText(
                            line.Text,
                            CultureInfo.CurrentCulture,
                            FlowDirection.LeftToRight,
                            typeface,
                            FontSize,
                            line.Foreground);
                        
                        // Indent error/system messages slightly for visual distinction
                        var xOffset = Padding + (line.IsError || line.IsSystem ? 2 : 0);
                        context.DrawText(formattedText, new Point(xOffset, y));
                    }
                }
                y += LineHeight;
            }
            
            // Draw current input line with prompt
            if (y + LineHeight > 0 && y < Bounds.Height)
            {
                var prompt = GetFullPrompt();
                var inputText = _currentInput.ToString();
                
                // Measure prompt width using underscore substitution for ALL spaces
                // This ensures consistent width measurement
                var promptForMeasure = prompt.Replace(' ', '_');
                var promptMeasureText = new FormattedText(
                    promptForMeasure,
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    FontSize,
                    PromptBrush);
                var promptWidth = promptMeasureText.Width;
                
                // Draw the actual prompt text
                var promptFormatted = new FormattedText(
                    prompt,
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    FontSize,
                    PromptBrush);
                context.DrawText(promptFormatted, new Point(Padding, y));
                
                // Draw input text
                var inputFormatted = new FormattedText(
                    inputText,
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    FontSize,
                    ForegroundBrush);
                context.DrawText(inputFormatted, new Point(Padding + promptWidth, y));
                
                // Draw cursor
                if (_isFocused && _cursorVisible)
                {
                    var textBeforeCursor = inputText.Substring(0, _cursorPosition);
                    // Use underscore substitution for ALL spaces to get accurate cursor position
                    var textForMeasure = textBeforeCursor.Replace(' ', '_');
                    var beforeCursorFormatted = new FormattedText(
                        textForMeasure,
                        CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight,
                        typeface,
                        FontSize,
                        ForegroundBrush);
                    
                    var cursorX = Padding + promptWidth + beforeCursorFormatted.Width;
                    var cursorHeight = LineHeight - 2;
                    var cursorY = y + 1;
                    
                    // Draw block cursor
                    var cursorRect = new Rect(cursorX, cursorY, 8, cursorHeight);
                    context.FillRectangle(CursorBrush, cursorRect);
                    
                    // Draw character under cursor in background color if there is one
                    if (_cursorPosition < inputText.Length)
                    {
                        var charUnderCursor = inputText[_cursorPosition].ToString();
                        var charFormatted = new FormattedText(
                            charUnderCursor,
                            CultureInfo.CurrentCulture,
                            FlowDirection.LeftToRight,
                            typeface,
                            FontSize,
                            BackgroundBrush);
                        context.DrawText(charFormatted, new Point(cursorX, y));
                    }
                }
            }
            
            // Update max scroll
            var totalHeight = (_outputLines.Count + 1) * LineHeight + Padding * 2;
            _maxScrollOffset = Math.Max(0, totalHeight - Bounds.Height);
        }
        
        // Draw subtle border when focused
        if (_isFocused)
        {
            var theme = AccentManager.Instance.CurrentTheme;
            var borderPen = new Pen(new SolidColorBrush(Color.FromArgb(100, theme.Primary.R, theme.Primary.G, theme.Primary.B)));
            context.DrawRectangle(null, borderPen, bounds);
        }
    }
    
    protected override Size MeasureOverride(Size availableSize)
    {
        return new Size(
            double.IsInfinity(availableSize.Width) ? 400 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 300 : availableSize.Height
        );
    }
}