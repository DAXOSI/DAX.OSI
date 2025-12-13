using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using DOSI.Core.Accent;

namespace DOSI.Core.Controls;

/// <summary>
/// A custom code editor control with syntax highlighting, line numbers, and code editing features.
/// </summary>
public class DosiCodeEditor : Control
{
    // Text storage
    private readonly List<StringBuilder> _lines = new() { new StringBuilder() };
    private int _cursorLine;
    private int _cursorColumn;
    private int _selectionStartLine = -1;
    private int _selectionStartColumn = -1;
    private int _selectionEndLine = -1;
    private int _selectionEndColumn = -1;
    private bool _isFocused;
    private bool _cursorVisible = true;
    private DispatcherTimer? _cursorBlinkTimer;
    
    // Scroll state
    private double _verticalScrollOffset;
    private double _horizontalScrollOffset;
    private int _firstVisibleLine;
    private int _visibleLineCount;
    
    // Scrollbar dragging
    private bool _isDraggingVerticalScrollbar;
    private double _scrollbarDragStartY;
    private double _scrollbarDragStartOffset;
    
    // Styling constants
    private const double LineHeight = 20;
    private const double LineNumberWidth = 50;
    private const double LeftPadding = 10;
    private const double TopPadding = 5;
    private const double FontSize = 13;
    private const double ScrollBarWidth = 12;
    
    // Syntax highlighting colors
    private static readonly IBrush KeywordBrush = new SolidColorBrush(Color.FromRgb(86, 156, 214));
    private static readonly IBrush TypeBrush = new SolidColorBrush(Color.FromRgb(78, 201, 176));
    private static readonly IBrush StringBrush = new SolidColorBrush(Color.FromRgb(214, 157, 133));
    private static readonly IBrush CommentBrush = new SolidColorBrush(Color.FromRgb(106, 153, 85));
    private static readonly IBrush NumberBrush = new SolidColorBrush(Color.FromRgb(181, 206, 168));
    private static readonly IBrush MethodBrush = new SolidColorBrush(Color.FromRgb(220, 220, 170));
    private static readonly IBrush DefaultBrush = new SolidColorBrush(Color.FromRgb(212, 212, 212));
    
    // C# keywords for syntax highlighting
    private static readonly HashSet<string> Keywords = new()
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
        "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
        "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
        "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
        "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
        "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true",
        "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "var",
        "virtual", "void", "volatile", "while", "async", "await", "nameof", "record", "init",
        "required", "get", "set", "value", "add", "remove", "partial", "yield", "when", "where"
    };
    
    private static readonly HashSet<string> TypeKeywords = new()
    {
        "bool", "byte", "char", "decimal", "double", "float", "int", "long", "object", "sbyte",
        "short", "string", "uint", "ulong", "ushort", "void", "var", "dynamic"
    };
    
    // Styled Properties
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<DosiCodeEditor, string>(nameof(Text), string.Empty);
    
    public static readonly StyledProperty<IBrush> BackgroundBrushProperty =
        AvaloniaProperty.Register<DosiCodeEditor, IBrush>(nameof(BackgroundBrush),
            new SolidColorBrush(Color.FromRgb(30, 30, 30)));
    
    public static readonly StyledProperty<IBrush> LineNumberBackgroundProperty =
        AvaloniaProperty.Register<DosiCodeEditor, IBrush>(nameof(LineNumberBackground),
            new SolidColorBrush(Color.FromRgb(37, 37, 38)));
    
    public static readonly StyledProperty<IBrush> LineNumberForegroundProperty =
        AvaloniaProperty.Register<DosiCodeEditor, IBrush>(nameof(LineNumberForeground),
            new SolidColorBrush(Color.FromRgb(133, 133, 133)));
    
    public static readonly StyledProperty<IBrush> CurrentLineBackgroundProperty =
        AvaloniaProperty.Register<DosiCodeEditor, IBrush>(nameof(CurrentLineBackground),
            new SolidColorBrush(Color.FromRgb(40, 40, 40)));
    
    public static readonly StyledProperty<IBrush> SelectionBrushProperty =
        AvaloniaProperty.Register<DosiCodeEditor, IBrush>(nameof(SelectionBrush),
            new SolidColorBrush(Color.FromArgb(100, 51, 153, 255)));
    
    public static readonly StyledProperty<IBrush> CursorBrushProperty =
        AvaloniaProperty.Register<DosiCodeEditor, IBrush>(nameof(CursorBrush), Brushes.White);
    
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<DosiCodeEditor, bool>(nameof(IsReadOnly));
    
    public static readonly StyledProperty<bool> ShowLineNumbersProperty =
        AvaloniaProperty.Register<DosiCodeEditor, bool>(nameof(ShowLineNumbers), true);
    
    public static readonly StyledProperty<bool> SyntaxHighlightingProperty =
        AvaloniaProperty.Register<DosiCodeEditor, bool>(nameof(SyntaxHighlighting), true);
    
    public string Text
    {
        get => GetValue(TextProperty);
        set
        {
            SetValue(TextProperty, value);
            SetTextInternal(value);
        }
    }
    
    public IBrush BackgroundBrush
    {
        get => GetValue(BackgroundBrushProperty);
        set => SetValue(BackgroundBrushProperty, value);
    }
    
    public IBrush LineNumberBackground
    {
        get => GetValue(LineNumberBackgroundProperty);
        set => SetValue(LineNumberBackgroundProperty, value);
    }
    
    public IBrush LineNumberForeground
    {
        get => GetValue(LineNumberForegroundProperty);
        set => SetValue(LineNumberForegroundProperty, value);
    }
    
    public IBrush CurrentLineBackground
    {
        get => GetValue(CurrentLineBackgroundProperty);
        set => SetValue(CurrentLineBackgroundProperty, value);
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
    
    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }
    
    public bool ShowLineNumbers
    {
        get => GetValue(ShowLineNumbersProperty);
        set => SetValue(ShowLineNumbersProperty, value);
    }
    
    public bool SyntaxHighlighting
    {
        get => GetValue(SyntaxHighlightingProperty);
        set => SetValue(SyntaxHighlightingProperty, value);
    }
    
    public int LineCount => _lines.Count;
    public int CurrentLine => _cursorLine + 1;
    public int CurrentColumn => _cursorColumn + 1;
    
    public event EventHandler? TextChanged;
    public event EventHandler? CursorPositionChanged;
    
    public DosiCodeEditor()
    {
        Focusable = true;
        ClipToBounds = true;
        MinWidth = 200;
        MinHeight = 100;
        Cursor = new Cursor(StandardCursorType.Ibeam);
        
        AccentManager.Instance.ThemeChanged += (_, e) =>
        {
            var lightColor = e.Theme.Light;
            SelectionBrush = new SolidColorBrush(Color.FromArgb(100, lightColor.R, lightColor.G, lightColor.B));
            InvalidateVisual();
        };
    }
    
    private void SetTextInternal(string text)
    {
        _lines.Clear();
        if (string.IsNullOrEmpty(text))
        {
            _lines.Add(new StringBuilder());
        }
        else
        {
            var lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            foreach (var line in lines)
                _lines.Add(new StringBuilder(line));
        }
        _cursorLine = 0;
        _cursorColumn = 0;
        ClearSelection();
        _verticalScrollOffset = 0;
        _horizontalScrollOffset = 0;
        InvalidateVisual();
    }
    
    private string GetTextInternal()
    {
        return string.Join(Environment.NewLine, _lines.Select(sb => sb.ToString()));
    }
    
    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        _isFocused = true;
        StartCursorBlink();
        InvalidateVisual();
    }
    
    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        _isFocused = false;
        StopCursorBlink();
        InvalidateVisual();
    }
    
    private void StartCursorBlink()
    {
        StopCursorBlink();
        _cursorVisible = true;
        _cursorBlinkTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(530) };
        _cursorBlinkTimer.Tick += (_, _) => { _cursorVisible = !_cursorVisible; InvalidateVisual(); };
        _cursorBlinkTimer.Start();
    }
    
    private void StopCursorBlink()
    {
        _cursorBlinkTimer?.Stop();
        _cursorBlinkTimer = null;
        _cursorVisible = true;
    }
    
    private void ResetCursorBlink()
    {
        if (_isFocused)
        {
            _cursorVisible = true;
            _cursorBlinkTimer?.Stop();
            _cursorBlinkTimer?.Start();
            InvalidateVisual();
        }
    }
    
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetPosition(this);
        var scrollbarX = Bounds.Width - ScrollBarWidth;
        
        if (point.X >= scrollbarX)
        {
            HandleVerticalScrollbarClick(point, e);
            return;
        }
        
        Focus();
        var (line, column) = GetPositionFromPoint(point);
        _cursorLine = line;
        _cursorColumn = column;
        
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            if (_selectionStartLine == -1)
            {
                _selectionStartLine = _cursorLine;
                _selectionStartColumn = _cursorColumn;
            }
            _selectionEndLine = line;
            _selectionEndColumn = column;
        }
        else
        {
            // Clear any existing selection and prepare for potential drag selection
            ClearSelection();
            // Set both start and end to the same position initially
            _selectionStartLine = line;
            _selectionStartColumn = column;
            _selectionEndLine = line;
            _selectionEndColumn = column;
        }
        
        ResetCursorBlink();
        CursorPositionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
        e.Handled = true;
    }
    
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        
        if (_isDraggingVerticalScrollbar)
        {
            var point = e.GetPosition(this);
            var delta = point.Y - _scrollbarDragStartY;
            var contentHeight = _lines.Count * LineHeight;
            var viewportHeight = Bounds.Height - TopPadding * 2;
            var maxScroll = Math.Max(0, contentHeight - viewportHeight);
            var scrollRatio = viewportHeight > 0 ? delta / viewportHeight : 0;
            _verticalScrollOffset = Math.Clamp(_scrollbarDragStartOffset + scrollRatio * contentHeight, 0, maxScroll);
            _firstVisibleLine = (int)(_verticalScrollOffset / LineHeight);
            InvalidateVisual();
            return;
        }
        
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && _selectionStartLine != -1)
        {
            var point = e.GetPosition(this);
            var (line, column) = GetPositionFromPoint(point);
            _cursorLine = line;
            _cursorColumn = column;
            _selectionEndLine = line;
            _selectionEndColumn = column;
            EnsureCursorVisible();
            CursorPositionChanged?.Invoke(this, EventArgs.Empty);
            InvalidateVisual();
        }
    }
    
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _isDraggingVerticalScrollbar = false;
        if (_selectionStartLine == _selectionEndLine && _selectionStartColumn == _selectionEndColumn)
            ClearSelection();
    }
    
    private void HandleVerticalScrollbarClick(Point point, PointerPressedEventArgs e)
    {
        var contentHeight = _lines.Count * LineHeight;
        var viewportHeight = Bounds.Height - TopPadding * 2;
        if (contentHeight <= viewportHeight) return;
        
        var thumbHeight = Math.Max(30, (viewportHeight / contentHeight) * viewportHeight);
        var maxThumbY = viewportHeight - thumbHeight;
        var thumbY = TopPadding + (_verticalScrollOffset / (contentHeight - viewportHeight)) * maxThumbY;
        
        if (point.Y >= thumbY && point.Y <= thumbY + thumbHeight)
        {
            _isDraggingVerticalScrollbar = true;
            _scrollbarDragStartY = point.Y;
            _scrollbarDragStartOffset = _verticalScrollOffset;
        }
        else
        {
            var maxScroll = contentHeight - viewportHeight;
            _verticalScrollOffset = point.Y < thumbY
                ? Math.Max(0, _verticalScrollOffset - viewportHeight)
                : Math.Min(maxScroll, _verticalScrollOffset + viewportHeight);
            _firstVisibleLine = (int)(_verticalScrollOffset / LineHeight);
            InvalidateVisual();
        }
        e.Handled = true;
    }
    
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var delta = e.Delta.Y * LineHeight * 3;
        var contentHeight = _lines.Count * LineHeight;
        var viewportHeight = Bounds.Height - TopPadding * 2;
        var maxScroll = Math.Max(0, contentHeight - viewportHeight);
        _verticalScrollOffset = Math.Clamp(_verticalScrollOffset - delta, 0, maxScroll);
        _firstVisibleLine = (int)(_verticalScrollOffset / LineHeight);
        InvalidateVisual();
        e.Handled = true;
    }
    
    private (int line, int column) GetPositionFromPoint(Point point)
    {
        var codeAreaX = ShowLineNumbers ? LineNumberWidth : 0;
        var line = (int)((point.Y - TopPadding + _verticalScrollOffset) / LineHeight);
        line = Math.Clamp(line, 0, _lines.Count - 1);
        
        // Calculate column by measuring actual text widths
        var clickX = point.X - codeAreaX - LeftPadding + _horizontalScrollOffset;
        var lineText = _lines[line].ToString();
        var typeface = new Typeface("Consolas, Courier New, monospace");
        
        // Find the column where clickX falls
        int column = 0;
        double currentWidth = 0;
        
        for (int i = 0; i < lineText.Length; i++)
        {
            var charText = new FormattedText(lineText.Substring(0, i + 1), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, Brushes.White);
            var nextWidth = charText.Width;
            
            // Check if click is closer to current position or next position
            if (clickX < (currentWidth + nextWidth) / 2)
            {
                column = i;
                break;
            }
            currentWidth = nextWidth;
            column = i + 1;
        }
        
        column = Math.Clamp(column, 0, lineText.Length);
        return (line, column);
    }
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var handled = true;
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        
        switch (e.Key)
        {
            case Key.Left: MoveCursorLeft(shift, ctrl); break;
            case Key.Right: MoveCursorRight(shift, ctrl); break;
            case Key.Up: MoveCursorUp(shift); break;
            case Key.Down: MoveCursorDown(shift); break;
            case Key.Home: MoveCursorHome(shift, ctrl); break;
            case Key.End: MoveCursorEnd(shift, ctrl); break;
            case Key.PageUp: MoveCursorPageUp(shift); break;
            case Key.PageDown: MoveCursorPageDown(shift); break;
            case Key.Back: if (!IsReadOnly) HandleBackspace(); break;
            case Key.Delete: if (!IsReadOnly) HandleDelete(); break;
            case Key.Enter: if (!IsReadOnly) HandleEnter(); break;
            case Key.Tab: if (!IsReadOnly) HandleTab(shift); break;
            case Key.A when ctrl: SelectAll(); break;
            case Key.C when ctrl: CopySelection(); break;
            case Key.X when ctrl: if (!IsReadOnly) CutSelection(); break;
            case Key.V when ctrl: if (!IsReadOnly) PasteFromClipboard(); break;
            default: handled = false; break;
        }
        
        if (handled) { ResetCursorBlink(); e.Handled = true; }
    }
    
    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (IsReadOnly || string.IsNullOrEmpty(e.Text)) return;
        
        DeleteSelection();
        foreach (var c in e.Text)
        {
            if (c >= 32 || c == '\t')
            {
                _lines[_cursorLine].Insert(_cursorColumn, c);
                _cursorColumn++;
            }
        }
        OnTextModified();
        ResetCursorBlink();
        EnsureCursorVisible();
        e.Handled = true;
    }
    
    private void MoveCursorLeft(bool shift, bool ctrl)
    {
        if (!shift) ClearSelection(); else StartSelection();
        if (ctrl)
        {
            if (_cursorColumn > 0)
            {
                var line = _lines[_cursorLine].ToString();
                _cursorColumn--;
                while (_cursorColumn > 0 && char.IsWhiteSpace(line[_cursorColumn])) _cursorColumn--;
                while (_cursorColumn > 0 && !char.IsWhiteSpace(line[_cursorColumn - 1])) _cursorColumn--;
            }
            else if (_cursorLine > 0) { _cursorLine--; _cursorColumn = _lines[_cursorLine].Length; }
        }
        else
        {
            if (_cursorColumn > 0) _cursorColumn--;
            else if (_cursorLine > 0) { _cursorLine--; _cursorColumn = _lines[_cursorLine].Length; }
        }
        if (shift) ExtendSelection();
        EnsureCursorVisible();
        CursorPositionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }
    
    private void MoveCursorRight(bool shift, bool ctrl)
    {
        if (!shift) ClearSelection(); else StartSelection();
        if (ctrl)
        {
            var line = _lines[_cursorLine].ToString();
            if (_cursorColumn < line.Length)
            {
                while (_cursorColumn < line.Length && !char.IsWhiteSpace(line[_cursorColumn])) _cursorColumn++;
                while (_cursorColumn < line.Length && char.IsWhiteSpace(line[_cursorColumn])) _cursorColumn++;
            }
            else if (_cursorLine < _lines.Count - 1) { _cursorLine++; _cursorColumn = 0; }
        }
        else
        {
            if (_cursorColumn < _lines[_cursorLine].Length) _cursorColumn++;
            else if (_cursorLine < _lines.Count - 1) { _cursorLine++; _cursorColumn = 0; }
        }
        if (shift) ExtendSelection();
        EnsureCursorVisible();
        CursorPositionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }
    
    private void MoveCursorUp(bool shift)
    {
        if (!shift) ClearSelection(); else StartSelection();
        if (_cursorLine > 0)
        {
            _cursorLine--;
            _cursorColumn = Math.Min(_cursorColumn, _lines[_cursorLine].Length);
        }
        if (shift) ExtendSelection();
        EnsureCursorVisible();
        CursorPositionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }
    
    private void MoveCursorDown(bool shift)
    {
        if (!shift) ClearSelection(); else StartSelection();
        if (_cursorLine < _lines.Count - 1)
        {
            _cursorLine++;
            _cursorColumn = Math.Min(_cursorColumn, _lines[_cursorLine].Length);
        }
        if (shift) ExtendSelection();
        EnsureCursorVisible();
        CursorPositionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }
    
    private void MoveCursorHome(bool shift, bool ctrl)
    {
        if (!shift) ClearSelection(); else StartSelection();
        if (ctrl) { _cursorLine = 0; _cursorColumn = 0; }
        else
        {
            var line = _lines[_cursorLine].ToString();
            var firstNonWhitespace = 0;
            while (firstNonWhitespace < line.Length && char.IsWhiteSpace(line[firstNonWhitespace])) firstNonWhitespace++;
            _cursorColumn = _cursorColumn == firstNonWhitespace ? 0 : firstNonWhitespace;
        }
        if (shift) ExtendSelection();
        EnsureCursorVisible();
        CursorPositionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }
    
    private void MoveCursorEnd(bool shift, bool ctrl)
    {
        if (!shift) ClearSelection(); else StartSelection();
        if (ctrl) _cursorLine = _lines.Count - 1;
        _cursorColumn = _lines[_cursorLine].Length;
        if (shift) ExtendSelection();
        EnsureCursorVisible();
        CursorPositionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }
    
    private void MoveCursorPageUp(bool shift)
    {
        if (!shift) ClearSelection(); else StartSelection();
        _cursorLine = Math.Max(0, _cursorLine - _visibleLineCount);
        _cursorColumn = Math.Min(_cursorColumn, _lines[_cursorLine].Length);
        if (shift) ExtendSelection();
        EnsureCursorVisible();
        CursorPositionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }
    
    private void MoveCursorPageDown(bool shift)
    {
        if (!shift) ClearSelection(); else StartSelection();
        _cursorLine = Math.Min(_lines.Count - 1, _cursorLine + _visibleLineCount);
        _cursorColumn = Math.Min(_cursorColumn, _lines[_cursorLine].Length);
        if (shift) ExtendSelection();
        EnsureCursorVisible();
        CursorPositionChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }
    
    private void HandleBackspace()
    {
        if (HasSelection()) DeleteSelection();
        else if (_cursorColumn > 0) { _lines[_cursorLine].Remove(_cursorColumn - 1, 1); _cursorColumn--; }
        else if (_cursorLine > 0)
        {
            _cursorColumn = _lines[_cursorLine - 1].Length;
            _lines[_cursorLine - 1].Append(_lines[_cursorLine]);
            _lines.RemoveAt(_cursorLine);
            _cursorLine--;
        }
        OnTextModified();
        EnsureCursorVisible();
    }
    
    private void HandleDelete()
    {
        if (HasSelection()) DeleteSelection();
        else if (_cursorColumn < _lines[_cursorLine].Length) _lines[_cursorLine].Remove(_cursorColumn, 1);
        else if (_cursorLine < _lines.Count - 1)
        {
            _lines[_cursorLine].Append(_lines[_cursorLine + 1]);
            _lines.RemoveAt(_cursorLine + 1);
        }
        OnTextModified();
    }
    
    private void HandleEnter()
    {
        DeleteSelection();
        var currentLine = _lines[_cursorLine].ToString();
        var indent = "";
        foreach (var c in currentLine) { if (c == ' ' || c == '\t') indent += c; else break; }
        if (_cursorColumn > 0 && currentLine.Length > 0)
        {
            var charBefore = _cursorColumn <= currentLine.Length ? currentLine[_cursorColumn - 1] : '\0';
            if (charBefore == '{') indent += "    ";
        }
        var remainder = _lines[_cursorLine].ToString().Substring(_cursorColumn);
        _lines[_cursorLine].Remove(_cursorColumn, _lines[_cursorLine].Length - _cursorColumn);
        _cursorLine++;
        _lines.Insert(_cursorLine, new StringBuilder(indent + remainder));
        _cursorColumn = indent.Length;
        OnTextModified();
        EnsureCursorVisible();
    }
    
    private void HandleTab(bool shift)
    {
        if (shift)
        {
            if (HasSelection())
            {
                var (startLine, _, endLine, _) = GetOrderedSelection();
                for (int i = startLine; i <= endLine; i++)
                {
                    var line = _lines[i].ToString();
                    if (line.StartsWith("    ")) _lines[i].Remove(0, 4);
                    else if (line.StartsWith("\t")) _lines[i].Remove(0, 1);
                }
            }
            else
            {
                var line = _lines[_cursorLine].ToString();
                if (line.StartsWith("    ")) { _lines[_cursorLine].Remove(0, 4); _cursorColumn = Math.Max(0, _cursorColumn - 4); }
                else if (line.StartsWith("\t")) { _lines[_cursorLine].Remove(0, 1); _cursorColumn = Math.Max(0, _cursorColumn - 1); }
            }
        }
        else
        {
            if (HasSelection())
            {
                var (startLine, _, endLine, _) = GetOrderedSelection();
                for (int i = startLine; i <= endLine; i++) _lines[i].Insert(0, "    ");
            }
            else { _lines[_cursorLine].Insert(_cursorColumn, "    "); _cursorColumn += 4; }
        }
        OnTextModified();
    }
    
    private void StartSelection()
    {
        if (_selectionStartLine == -1)
        {
            _selectionStartLine = _cursorLine;
            _selectionStartColumn = _cursorColumn;
            _selectionEndLine = _cursorLine;
            _selectionEndColumn = _cursorColumn;
        }
    }
    
    private void ExtendSelection() { _selectionEndLine = _cursorLine; _selectionEndColumn = _cursorColumn; }
    private void ClearSelection() { _selectionStartLine = -1; _selectionStartColumn = -1; _selectionEndLine = -1; _selectionEndColumn = -1; }
    private bool HasSelection() => _selectionStartLine != -1 && (_selectionStartLine != _selectionEndLine || _selectionStartColumn != _selectionEndColumn);
    
    private (int startLine, int startCol, int endLine, int endCol) GetOrderedSelection()
    {
        if (_selectionStartLine < _selectionEndLine || (_selectionStartLine == _selectionEndLine && _selectionStartColumn <= _selectionEndColumn))
            return (_selectionStartLine, _selectionStartColumn, _selectionEndLine, _selectionEndColumn);
        return (_selectionEndLine, _selectionEndColumn, _selectionStartLine, _selectionStartColumn);
    }
    
    private void DeleteSelection()
    {
        if (!HasSelection()) return;
        var (startLine, startCol, endLine, endCol) = GetOrderedSelection();
        if (startLine == endLine) _lines[startLine].Remove(startCol, endCol - startCol);
        else
        {
            _lines[startLine].Remove(startCol, _lines[startLine].Length - startCol);
            _lines[startLine].Append(_lines[endLine].ToString().Substring(endCol));
            for (int i = endLine; i > startLine; i--) _lines.RemoveAt(i);
        }
        _cursorLine = startLine;
        _cursorColumn = startCol;
        ClearSelection();
    }
    
    private void SelectAll()
    {
        _selectionStartLine = 0;
        _selectionStartColumn = 0;
        _selectionEndLine = _lines.Count - 1;
        _selectionEndColumn = _lines[_lines.Count - 1].Length;
        _cursorLine = _selectionEndLine;
        _cursorColumn = _selectionEndColumn;
        InvalidateVisual();
    }
    
    private string GetSelectedText()
    {
        if (!HasSelection()) return string.Empty;
        var (startLine, startCol, endLine, endCol) = GetOrderedSelection();
        if (startLine == endLine) return _lines[startLine].ToString().Substring(startCol, endCol - startCol);
        var sb = new StringBuilder();
        sb.Append(_lines[startLine].ToString().Substring(startCol));
        for (int i = startLine + 1; i < endLine; i++) { sb.AppendLine(); sb.Append(_lines[i]); }
        sb.AppendLine();
        sb.Append(_lines[endLine].ToString().Substring(0, endCol));
        return sb.ToString();
    }
    
    private async void CopySelection()
    {
        var text = GetSelectedText();
        if (string.IsNullOrEmpty(text)) return;
        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard != null) await clipboard.SetTextAsync(text);
        }
        catch (Exception)
        {
            // Clipboard operation failed - ignore silently as this is non-critical
        }
    }
    
    private void CutSelection() { CopySelection(); DeleteSelection(); OnTextModified(); }
    
    private async void PasteFromClipboard()
    {
        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null) return;
            var text = await clipboard.TryGetTextAsync();
            if (string.IsNullOrEmpty(text)) return;
            DeleteSelection();
            InsertText(text);
            OnTextModified();
        }
        catch (Exception)
        {
            // Clipboard operation failed - ignore silently as this is non-critical
        }
    }
    
    public void InsertText(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        var lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        if (lines.Length == 1) { _lines[_cursorLine].Insert(_cursorColumn, lines[0]); _cursorColumn += lines[0].Length; }
        else
        {
            var remainder = _lines[_cursorLine].ToString().Substring(_cursorColumn);
            _lines[_cursorLine].Remove(_cursorColumn, _lines[_cursorLine].Length - _cursorColumn);
            _lines[_cursorLine].Append(lines[0]);
            for (int i = 1; i < lines.Length - 1; i++) { _cursorLine++; _lines.Insert(_cursorLine, new StringBuilder(lines[i])); }
            _cursorLine++;
            _lines.Insert(_cursorLine, new StringBuilder(lines[lines.Length - 1] + remainder));
            _cursorColumn = lines[lines.Length - 1].Length;
        }
        EnsureCursorVisible();
        InvalidateVisual();
    }
    
    private void OnTextModified()
    {
        SetValue(TextProperty, GetTextInternal());
        TextChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }
    
    private void EnsureCursorVisible()
    {
        var viewportHeight = Bounds.Height - TopPadding * 2;
        _visibleLineCount = (int)(viewportHeight / LineHeight);
        var cursorY = _cursorLine * LineHeight;
        if (cursorY < _verticalScrollOffset) _verticalScrollOffset = cursorY;
        else if (cursorY + LineHeight > _verticalScrollOffset + viewportHeight) _verticalScrollOffset = cursorY + LineHeight - viewportHeight;
        _firstVisibleLine = (int)(_verticalScrollOffset / LineHeight);
        var codeAreaX = ShowLineNumbers ? LineNumberWidth : 0;
        var viewportWidth = Bounds.Width - codeAreaX - ScrollBarWidth - LeftPadding * 2;
        
        // Use measured text width for cursor position
        var lineText = _cursorLine < _lines.Count ? _lines[_cursorLine].ToString() : "";
        var textUpToCursor = _cursorColumn <= lineText.Length ? lineText.Substring(0, _cursorColumn) : lineText;
        var typeface = new Typeface("Consolas, Courier New, monospace");
        var measuredText = new FormattedText(textUpToCursor, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, Brushes.White);
        var cursorX = measuredText.Width;
        
        if (cursorX < _horizontalScrollOffset) _horizontalScrollOffset = cursorX;
        else if (cursorX > _horizontalScrollOffset + viewportWidth - 10) _horizontalScrollOffset = cursorX - viewportWidth + 10;
    }
    
    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(0, 0, Bounds.Width, Bounds.Height);
        var codeAreaX = ShowLineNumbers ? LineNumberWidth : 0;
        context.FillRectangle(BackgroundBrush, bounds);
        if (ShowLineNumbers) context.FillRectangle(LineNumberBackground, new Rect(0, 0, LineNumberWidth, bounds.Height));
        
        var viewportHeight = bounds.Height - TopPadding * 2;
        _visibleLineCount = (int)(viewportHeight / LineHeight) + 1;
        var typeface = new Typeface("Consolas, Courier New, monospace");
        
        for (int i = 0; i < _visibleLineCount && _firstVisibleLine + i < _lines.Count; i++)
        {
            var lineIndex = _firstVisibleLine + i;
            var y = TopPadding + i * LineHeight;
            
            if (lineIndex == _cursorLine && _isFocused)
                context.FillRectangle(CurrentLineBackground, new Rect(codeAreaX, y, bounds.Width - codeAreaX - ScrollBarWidth, LineHeight));
            
            if (ShowLineNumbers)
            {
                var lineNumText = new FormattedText((lineIndex + 1).ToString(), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, LineNumberForeground);
                context.DrawText(lineNumText, new Point(LineNumberWidth - lineNumText.Width - 10, y + (LineHeight - lineNumText.Height) / 2));
            }
            
            if (HasSelection()) DrawSelectionHighlight(context, lineIndex, y, codeAreaX);
            
            var lineText = _lines[lineIndex].ToString();
            DrawLineWithSyntaxHighlighting(context, lineText, codeAreaX + LeftPadding - _horizontalScrollOffset, y + (LineHeight - FontSize) / 2, typeface);
        }
        
        if (_isFocused && _cursorVisible)
        {
            var cursorY = TopPadding + (_cursorLine - _firstVisibleLine) * LineHeight;
            // Measure actual text width up to cursor position
            var lineText = _cursorLine < _lines.Count ? _lines[_cursorLine].ToString() : "";
            var textUpToCursor = _cursorColumn <= lineText.Length ? lineText.Substring(0, _cursorColumn) : lineText;
            var measuredText = new FormattedText(textUpToCursor, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, Brushes.White);
            var cursorX = codeAreaX + LeftPadding + measuredText.Width - _horizontalScrollOffset;
            if (cursorY >= TopPadding && cursorY < bounds.Height - TopPadding)
                context.FillRectangle(CursorBrush, new Rect(cursorX, cursorY + 2, 2, LineHeight - 4));
        }
        
        DrawVerticalScrollbar(context, bounds);
        if (ShowLineNumbers) context.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(50, 50, 50))), new Point(LineNumberWidth, 0), new Point(LineNumberWidth, bounds.Height));
    }
    
    private double MeasureTextWidth(string text, Typeface typeface)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        var formattedText = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, Brushes.White);
        return formattedText.Width;
    }
    
    private void DrawSelectionHighlight(DrawingContext context, int lineIndex, double y, double codeAreaX)
    {
        var (startLine, startCol, endLine, endCol) = GetOrderedSelection();
        if (lineIndex < startLine || lineIndex > endLine) return;
        
        var lineText = _lines[lineIndex].ToString();
        var typeface = new Typeface("Consolas, Courier New, monospace");
        
        double startX, endX;
        if (lineIndex == startLine && lineIndex == endLine)
        {
            startX = codeAreaX + LeftPadding + MeasureTextWidth(lineText.Substring(0, Math.Min(startCol, lineText.Length)), typeface) - _horizontalScrollOffset;
            endX = codeAreaX + LeftPadding + MeasureTextWidth(lineText.Substring(0, Math.Min(endCol, lineText.Length)), typeface) - _horizontalScrollOffset;
        }
        else if (lineIndex == startLine)
        {
            startX = codeAreaX + LeftPadding + MeasureTextWidth(lineText.Substring(0, Math.Min(startCol, lineText.Length)), typeface) - _horizontalScrollOffset;
            endX = codeAreaX + LeftPadding + MeasureTextWidth(lineText, typeface) - _horizontalScrollOffset;
        }
        else if (lineIndex == endLine)
        {
            startX = codeAreaX + LeftPadding - _horizontalScrollOffset;
            endX = codeAreaX + LeftPadding + MeasureTextWidth(lineText.Substring(0, Math.Min(endCol, lineText.Length)), typeface) - _horizontalScrollOffset;
        }
        else
        {
            startX = codeAreaX + LeftPadding - _horizontalScrollOffset;
            endX = codeAreaX + LeftPadding + MeasureTextWidth(lineText, typeface) - _horizontalScrollOffset;
        }
        context.FillRectangle(SelectionBrush, new Rect(startX, y, Math.Max(0, endX - startX), LineHeight));
    }
    
    private void DrawLineWithSyntaxHighlighting(DrawingContext context, string line, double x, double y, Typeface typeface)
    {
        if (string.IsNullOrEmpty(line)) return;
        
        if (!SyntaxHighlighting)
        {
            var text = new FormattedText(line, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, DefaultBrush);
            context.DrawText(text, new Point(x, y));
            return;
        }
        
        var tokens = TokenizeLine(line);
        var currentX = x;
        
        foreach (var token in tokens)
        {
            var brush = GetBrushForToken(token.Type);
            var text = new FormattedText(token.Text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, brush);
            context.DrawText(text, new Point(currentX, y));
            currentX += text.WidthIncludingTrailingWhitespace;
        }
    }
    
    private List<(string Text, TokenType Type)> TokenizeLine(string line)
    {
        var tokens = new List<(string Text, TokenType Type)>();
        var i = 0;
        while (i < line.Length)
        {
            if (char.IsWhiteSpace(line[i])) { var start = i; while (i < line.Length && char.IsWhiteSpace(line[i])) i++; tokens.Add((line.Substring(start, i - start), TokenType.Default)); continue; }
            if (i < line.Length - 1 && line[i] == '/' && line[i + 1] == '/') { tokens.Add((line.Substring(i), TokenType.Comment)); break; }
            if (line[i] == '"' || line[i] == '\'') { var quote = line[i]; var start = i; i++; while (i < line.Length && line[i] != quote) { if (line[i] == '\\' && i + 1 < line.Length) i++; i++; } if (i < line.Length) i++; tokens.Add((line.Substring(start, i - start), TokenType.String)); continue; }
            if (char.IsDigit(line[i])) { var start = i; while (i < line.Length && (char.IsDigit(line[i]) || line[i] == '.' || line[i] == 'f' || line[i] == 'd' || line[i] == 'm')) i++; tokens.Add((line.Substring(start, i - start), TokenType.Number)); continue; }
            if (char.IsLetter(line[i]) || line[i] == '_' || line[i] == '@') { var start = i; while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '_')) i++; var word = line.Substring(start, i - start); TokenType type; if (Keywords.Contains(word)) type = TypeKeywords.Contains(word) ? TokenType.Type : TokenType.Keyword; else if (i < line.Length && line[i] == '(') type = TokenType.Method; else if (char.IsUpper(word[0])) type = TokenType.Type; else type = TokenType.Default; tokens.Add((word, type)); continue; }
            tokens.Add((line[i].ToString(), TokenType.Default)); i++;
        }
        return tokens;
    }
    
    private IBrush GetBrushForToken(TokenType type) => type switch { TokenType.Keyword => KeywordBrush, TokenType.Type => TypeBrush, TokenType.String => StringBrush, TokenType.Comment => CommentBrush, TokenType.Number => NumberBrush, TokenType.Method => MethodBrush, _ => DefaultBrush };
    
    private void DrawVerticalScrollbar(DrawingContext context, Rect bounds)
    {
        var contentHeight = _lines.Count * LineHeight;
        var viewportHeight = bounds.Height - TopPadding * 2;
        if (contentHeight <= viewportHeight) return;
        var scrollbarX = bounds.Width - ScrollBarWidth;
        context.FillRectangle(new SolidColorBrush(Color.FromRgb(45, 45, 45)), new Rect(scrollbarX, 0, ScrollBarWidth, bounds.Height));
        var thumbHeight = Math.Max(30, (viewportHeight / contentHeight) * viewportHeight);
        var maxThumbY = viewportHeight - thumbHeight;
        var thumbY = TopPadding + (_verticalScrollOffset / (contentHeight - viewportHeight)) * maxThumbY;
        var thumbBrush = _isDraggingVerticalScrollbar ? new SolidColorBrush(Color.FromRgb(120, 120, 120)) : new SolidColorBrush(Color.FromRgb(80, 80, 80));
        context.FillRectangle(thumbBrush, new Rect(scrollbarX + 2, thumbY, ScrollBarWidth - 4, thumbHeight));
    }
    
    private enum TokenType { Default, Keyword, Type, String, Comment, Number, Method }
    
    public void GoToLine(int lineNumber) { _cursorLine = Math.Clamp(lineNumber - 1, 0, _lines.Count - 1); _cursorColumn = 0; ClearSelection(); EnsureCursorVisible(); CursorPositionChanged?.Invoke(this, EventArgs.Empty); InvalidateVisual(); }
    public void SetCursorPosition(int line, int column) { _cursorLine = Math.Clamp(line - 1, 0, _lines.Count - 1); _cursorColumn = Math.Clamp(column - 1, 0, _lines[_cursorLine].Length); ClearSelection(); EnsureCursorVisible(); CursorPositionChanged?.Invoke(this, EventArgs.Empty); InvalidateVisual(); }
    public string GetLine(int lineNumber) { var index = lineNumber - 1; return index >= 0 && index < _lines.Count ? _lines[index].ToString() : string.Empty; }
}
