using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using DOSI.Core.Accent;

namespace DOSI.Core.Controls;

public class DosiListBoxItem
{
    public string Text { get; set; } = string.Empty;
    public object? Tag { get; set; }
    public bool IsEnabled { get; set; } = true;
    public IBrush? Foreground { get; set; }
    public IBrush? Background { get; set; }
    
    public DosiListBoxItem() { }
    
    public DosiListBoxItem(string text, object? tag = null)
    {
        Text = text;
        Tag = tag;
    }
    
    public override string ToString() => Tag != null ? $"{Text} ({Tag})" : Text;
    
    public void SetForeground(IBrush brush)
    {
        Foreground = brush;
    }
}

public class DosiListBox : Control
{
    // State
    private readonly ObservableCollection<DosiListBoxItem> _items = new();
    private int _selectedIndex = -1;
    private int _hoveredIndex = -1;
    private double _scrollOffset;
    private double _maxScrollOffset;
    private bool _isFocused;
    private double _actualRenderHeight; // Actual height based on content
    
    // Scrollbar dragging state
    private bool _isDraggingScrollbar;
    private double _scrollbarDragStartY;
    private double _scrollbarDragStartOffset;
    private bool _isScrollbarHovered;
    
    // Styling constants
    private const double ItemHeight = 28;
    private const double ItemPadding = 10;
    private const double BorderThickness = 1;
    private const double CornerRadius = 4;
    private const double FontSize = 14;
    private const double ScrollBarWidth = 8;
    
    // Styled Properties
    public static readonly StyledProperty<IBrush> BackgroundBrushProperty =
        AvaloniaProperty.Register<DosiListBox, IBrush>(nameof(BackgroundBrush), Brushes.White);
    
    public static readonly StyledProperty<IBrush> ForegroundBrushProperty =
        AvaloniaProperty.Register<DosiListBox, IBrush>(nameof(ForegroundBrush), Brushes.Black);
    
    public static readonly StyledProperty<IBrush> BorderBrushProperty =
        AvaloniaProperty.Register<DosiListBox, IBrush>(nameof(BorderBrush),
            new SolidColorBrush(Color.FromRgb(200, 200, 200)));
    
    public static readonly StyledProperty<IBrush> FocusBorderBrushProperty =
        AvaloniaProperty.Register<DosiListBox, IBrush>(nameof(FocusBorderBrush),
            new SolidColorBrush(Color.FromRgb(0, 120, 215)));
    
    public static readonly StyledProperty<IBrush> SelectionBrushProperty =
        AvaloniaProperty.Register<DosiListBox, IBrush>(nameof(SelectionBrush),
            new SolidColorBrush(Color.FromRgb(0, 120, 215)));
    
    public static readonly StyledProperty<IBrush> HoverBrushProperty =
        AvaloniaProperty.Register<DosiListBox, IBrush>(nameof(HoverBrush),
            new SolidColorBrush(Color.FromArgb(40, 0, 120, 215)));
    
    public static readonly StyledProperty<IBrush> DisabledForegroundBrushProperty =
        AvaloniaProperty.Register<DosiListBox, IBrush>(nameof(DisabledForegroundBrush),
            new SolidColorBrush(Color.FromRgb(160, 160, 160)));
    
    public static readonly StyledProperty<IBrush> ScrollBarBrushProperty =
        AvaloniaProperty.Register<DosiListBox, IBrush>(nameof(ScrollBarBrush),
            new SolidColorBrush(Color.FromArgb(100, 128, 128, 128)));
    
    public static readonly StyledProperty<bool> AllowMultipleSelectionProperty =
        AvaloniaProperty.Register<DosiListBox, bool>(nameof(AllowMultipleSelection));
    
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
    
    public IBrush HoverBrush
    {
        get => GetValue(HoverBrushProperty);
        set => SetValue(HoverBrushProperty, value);
    }
    
    public IBrush DisabledForegroundBrush
    {
        get => GetValue(DisabledForegroundBrushProperty);
        set => SetValue(DisabledForegroundBrushProperty, value);
    }
    
    public IBrush ScrollBarBrush
    {
        get => GetValue(ScrollBarBrushProperty);
        set => SetValue(ScrollBarBrushProperty, value);
    }
    
    public bool AllowMultipleSelection
    {
        get => GetValue(AllowMultipleSelectionProperty);
        set => SetValue(AllowMultipleSelectionProperty, value);
    }
    
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (value >= -1 && value < _items.Count && _selectedIndex != value)
            {
                _selectedIndex = value;
                SelectionChanged?.Invoke(this, new DosiListBoxSelectionChangedEventArgs(SelectedItem));
                EnsureVisible(_selectedIndex);
                InvalidateVisual();
            }
        }
    }
    
    public DosiListBoxItem? SelectedItem
    {
        get => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;
        set
        {
            if (value == null)
            {
                SelectedIndex = -1;
            }
            else
            {
                var index = _items.IndexOf(value);
                if (index >= 0)
                {
                    SelectedIndex = index;
                }
            }
        }
    }
    
    public ObservableCollection<DosiListBoxItem> Items => _items;
    
    public int ItemCount => _items.Count;
    
    // Events
    public event EventHandler<DosiListBoxSelectionChangedEventArgs>? SelectionChanged;
    public event EventHandler<DosiListBoxItemEventArgs>? ItemDoubleClicked;
    
    public DosiListBox()
    {
        Focusable = true;
        ClipToBounds = true;
        Height = 150;
        MinWidth = 100;
        
        // Update accent colors
        UpdateAccentColors(AccentManager.Instance.CurrentTheme);
        
        // Listen for theme changes
        AccentManager.Instance.ThemeChanged += (_, e) =>
        {
            UpdateAccentColors(e.Theme);
            InvalidateVisual();
        };
        
        // Listen for collection changes
        _items.CollectionChanged += OnItemsCollectionChanged;
    }
    
    private void UpdateAccentColors(AccentTheme theme)
    {
        FocusBorderBrush = new SolidColorBrush(theme.Primary);
        SelectionBrush = new SolidColorBrush(theme.Primary);
        HoverBrush = new SolidColorBrush(Color.FromArgb(40, theme.Primary.R, theme.Primary.G, theme.Primary.B));
    }
    
    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Adjust selected index if items were removed
        if (e.Action == NotifyCollectionChangedAction.Remove || e.Action == NotifyCollectionChangedAction.Reset)
        {
            if (_selectedIndex >= _items.Count)
            {
                _selectedIndex = _items.Count - 1;
            }
        }
        
        // Recalculate render height when items change
        var contentHeight = _items.Count * ItemHeight + BorderThickness * 2;
        _actualRenderHeight = Math.Min(Bounds.Height > 0 ? Bounds.Height : contentHeight, contentHeight);
        
        UpdateScrollBounds();
        InvalidateMeasure(); // Request re-layout
        InvalidateVisual();
    }
    
    private void UpdateScrollBounds()
    {
        var totalHeight = _items.Count * ItemHeight;
        var contentHeight = _items.Count * ItemHeight + BorderThickness * 2;
        var visibleHeight = (_actualRenderHeight > 0 ? _actualRenderHeight : Math.Min(Bounds.Height, contentHeight)) - BorderThickness * 2;
        _maxScrollOffset = Math.Max(0, totalHeight - visibleHeight);
        _scrollOffset = Math.Clamp(_scrollOffset, 0, _maxScrollOffset);
    }
    
    private void EnsureVisible(int index)
    {
        if (index < 0 || index >= _items.Count) return;
        
        var itemTop = index * ItemHeight;
        var itemBottom = itemTop + ItemHeight;
        var visibleTop = _scrollOffset;
        var visibleBottom = _scrollOffset + Bounds.Height - BorderThickness * 2;
        
        if (itemTop < visibleTop)
        {
            _scrollOffset = itemTop;
        }
        else if (itemBottom > visibleBottom)
        {
            _scrollOffset = itemBottom - (Bounds.Height - BorderThickness * 2);
        }
        
        _scrollOffset = Math.Clamp(_scrollOffset, 0, _maxScrollOffset);
    }
    
    private int GetItemIndexAtPoint(Point point)
    {
        var y = point.Y - BorderThickness + _scrollOffset;
        var index = (int)(y / ItemHeight);
        
        if (index >= 0 && index < _items.Count && point.X >= BorderThickness && point.X < Bounds.Width - BorderThickness - ScrollBarWidth)
        {
            return index;
        }
        return -1;
    }
    
    // Public methods
    public void AddItem(string text, object? tag = null)
    {
        _items.Add(new DosiListBoxItem(text, tag));
    }
    
    public void AddItem(DosiListBoxItem item)
    {
        _items.Add(item);
    }
    
    public void RemoveItem(DosiListBoxItem item)
    {
        _items.Remove(item);
    }
    
    public void RemoveItemAt(int index)
    {
        if (index >= 0 && index < _items.Count)
        {
            _items.RemoveAt(index);
        }
    }
    
    public void ClearItems()
    {
        _items.Clear();
        _selectedIndex = -1;
    }
    
    public void ScrollToTop()
    {
        _scrollOffset = 0;
        InvalidateVisual();
    }
    
    public void ScrollToBottom()
    {
        _scrollOffset = _maxScrollOffset;
        InvalidateVisual();
    }
    
    // Event handlers
    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        _isFocused = true;
        InvalidateVisual();
    }
    
    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        _isFocused = false;
        InvalidateVisual();
    }
    
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        
        var point = e.GetPosition(this);
        
        // Check if clicking on scrollbar area
        if (_maxScrollOffset > 0 && IsPointInScrollbarArea(point))
        {
            var thumbBounds = GetScrollbarThumbBounds();
            if (thumbBounds.Contains(point))
            {
                // Start dragging the thumb
                _isDraggingScrollbar = true;
                _scrollbarDragStartY = point.Y;
                _scrollbarDragStartOffset = _scrollOffset;
                e.Pointer.Capture(this);
            }
            else
            {
                // Click on track - jump to position
                var scrollBarTrackY = BorderThickness + 2;
                var scrollBarTrackHeight = _actualRenderHeight - BorderThickness * 2 - 4;
                var thumbHeight = GetScrollbarThumbHeight();
                var clickRatio = (point.Y - scrollBarTrackY - thumbHeight / 2) / (scrollBarTrackHeight - thumbHeight);
                _scrollOffset = Math.Clamp(clickRatio * _maxScrollOffset, 0, _maxScrollOffset);
                InvalidateVisual();
            }
            e.Handled = true;
            return;
        }
        
        var index = GetItemIndexAtPoint(point);
        
        if (index >= 0 && _items[index].IsEnabled)
        {
            SelectedIndex = index;
            
            if (e.ClickCount == 2)
            {
                ItemDoubleClicked?.Invoke(this, new DosiListBoxItemEventArgs(_items[index], index));
            }
        }
        
        e.Handled = true;
    }
    
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        
        var point = e.GetPosition(this);
        
        // Handle scrollbar dragging
        if (_isDraggingScrollbar)
        {
            var scrollBarTrackHeight = _actualRenderHeight - BorderThickness * 2 - 4;
            var thumbHeight = GetScrollbarThumbHeight();
            var dragDelta = point.Y - _scrollbarDragStartY;
            var scrollDelta = (scrollBarTrackHeight - thumbHeight) > 0 
                ? dragDelta / (scrollBarTrackHeight - thumbHeight) * _maxScrollOffset 
                : 0;
            _scrollOffset = Math.Clamp(_scrollbarDragStartOffset + scrollDelta, 0, _maxScrollOffset);
            InvalidateVisual();
            return;
        }
        
        // Check scrollbar hover
        var wasScrollbarHovered = _isScrollbarHovered;
        _isScrollbarHovered = _maxScrollOffset > 0 && IsPointInScrollbarArea(point);
        
        if (wasScrollbarHovered != _isScrollbarHovered)
        {
            InvalidateVisual();
        }
        
        var newHoveredIndex = GetItemIndexAtPoint(point);
        
        if (newHoveredIndex != _hoveredIndex)
        {
            _hoveredIndex = newHoveredIndex;
            InvalidateVisual();
        }
    }
    
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        
        if (_isDraggingScrollbar)
        {
            _isDraggingScrollbar = false;
            e.Pointer.Capture(null);
            InvalidateVisual();
        }
    }
    
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hoveredIndex = -1;
        _isScrollbarHovered = false;
        InvalidateVisual();
    }
    
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        
        var delta = e.Delta.Y * ItemHeight * 2;
        _scrollOffset = Math.Clamp(_scrollOffset - delta, 0, _maxScrollOffset);
        
        // Update hovered index after scroll
        var point = e.GetPosition(this);
        _hoveredIndex = GetItemIndexAtPoint(point);
        
        InvalidateVisual();
        e.Handled = true;
    }
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        if (!_isFocused) return;
        
        switch (e.Key)
        {
            case Key.Up:
                if (_selectedIndex > 0)
                {
                    // Find previous enabled item
                    for (int i = _selectedIndex - 1; i >= 0; i--)
                    {
                        if (_items[i].IsEnabled)
                        {
                            SelectedIndex = i;
                            break;
                        }
                    }
                }
                e.Handled = true;
                break;
                
            case Key.Down:
                if (_selectedIndex < _items.Count - 1)
                {
                    // Find next enabled item
                    for (int i = _selectedIndex + 1; i < _items.Count; i++)
                    {
                        if (_items[i].IsEnabled)
                        {
                            SelectedIndex = i;
                            break;
                        }
                    }
                }
                else if (_selectedIndex == -1 && _items.Count > 0)
                {
                    // Select first enabled item
                    for (int i = 0; i < _items.Count; i++)
                    {
                        if (_items[i].IsEnabled)
                        {
                            SelectedIndex = i;
                            break;
                        }
                    }
                }
                e.Handled = true;
                break;
                
            case Key.Home:
                // Select first enabled item
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_items[i].IsEnabled)
                    {
                        SelectedIndex = i;
                        break;
                    }
                }
                e.Handled = true;
                break;
                
            case Key.End:
                // Select last enabled item
                for (int i = _items.Count - 1; i >= 0; i--)
                {
                    if (_items[i].IsEnabled)
                    {
                        SelectedIndex = i;
                        break;
                    }
                }
                e.Handled = true;
                break;
                
            case Key.PageUp:
                {
                    var visibleCount = (int)(Bounds.Height / ItemHeight);
                    var targetIndex = Math.Max(0, _selectedIndex - visibleCount);
                    for (int i = targetIndex; i < _items.Count; i++)
                    {
                        if (_items[i].IsEnabled)
                        {
                            SelectedIndex = i;
                            break;
                        }
                    }
                }
                e.Handled = true;
                break;
                
            case Key.PageDown:
                {
                    var visibleCount = (int)(Bounds.Height / ItemHeight);
                    var targetIndex = Math.Min(_items.Count - 1, _selectedIndex + visibleCount);
                    for (int i = targetIndex; i >= 0; i--)
                    {
                        if (_items[i].IsEnabled)
                        {
                            SelectedIndex = i;
                            break;
                        }
                    }
                }
                e.Handled = true;
                break;
                
            case Key.Enter:
            case Key.Space:
                if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
                {
                    ItemDoubleClicked?.Invoke(this, new DosiListBoxItemEventArgs(_items[_selectedIndex], _selectedIndex));
                }
                e.Handled = true;
                break;
        }
    }
    
    // Scrollbar helper methods
    private bool IsPointInScrollbarArea(Point point)
    {
        var scrollBarX = Bounds.Width - ScrollBarWidth - BorderThickness - 2;
        return point.X >= scrollBarX && point.X <= Bounds.Width - BorderThickness;
    }
    
    private double GetScrollbarThumbHeight()
    {
        var scrollBarTrackHeight = _actualRenderHeight - BorderThickness * 2 - 4;
        var contentHeight = _items.Count * ItemHeight;
        if (contentHeight <= 0) return scrollBarTrackHeight;
        var visibleRatio = (_actualRenderHeight - BorderThickness * 2) / contentHeight;
        return Math.Max(20, scrollBarTrackHeight * visibleRatio);
    }
    
    private Rect GetScrollbarThumbBounds()
    {
        var scrollBarX = Bounds.Width - ScrollBarWidth - BorderThickness - 2;
        var scrollBarTrackY = BorderThickness + 2;
        var scrollBarTrackHeight = _actualRenderHeight - BorderThickness * 2 - 4;
        var thumbHeight = GetScrollbarThumbHeight();
        var scrollRatio = _maxScrollOffset > 0 ? _scrollOffset / _maxScrollOffset : 0;
        var thumbY = scrollBarTrackY + (scrollBarTrackHeight - thumbHeight) * scrollRatio;
        return new Rect(scrollBarX, thumbY, ScrollBarWidth, thumbHeight);
    }
    
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        
        // Use actual render height based on content (set in ArrangeOverride)
        var contentHeight = _items.Count * ItemHeight + BorderThickness * 2;
        var renderHeight = _actualRenderHeight > 0 ? _actualRenderHeight : Math.Min(Bounds.Height, contentHeight);
        
        var bounds = new Rect(0, 0, Bounds.Width, renderHeight);
        var cornerRadius = new CornerRadius(CornerRadius);
        
        // Draw background
        var backgroundGeometry = CreateRoundedRectGeometry(bounds, cornerRadius);
        context.DrawGeometry(BackgroundBrush, null, backgroundGeometry);
        
        // Draw border
        var borderBrush = _isFocused ? FocusBorderBrush : BorderBrush;
        var borderPen = new Pen(borderBrush);
        context.DrawGeometry(null, borderPen, backgroundGeometry);
        
        // Create clipping region for items
        var contentBounds = new Rect(
            BorderThickness,
            BorderThickness,
            Bounds.Width - BorderThickness * 2,
            renderHeight - BorderThickness * 2);
        
        using (context.PushClip(contentBounds))
        {
            var typeface = new Typeface(FontFamily.Default);
            var y = BorderThickness - _scrollOffset;
            
            // Only show scrollbar space if we need scrolling
            var needsScrollbar = contentHeight > renderHeight;
            var scrollBarSpace = needsScrollbar ? ScrollBarWidth + 4 : 0;
            
            // Inset for selection/hover so it doesn't touch the border
            const double selectionInset = 2;
            
            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                var itemTop = y;
                var itemBottom = y + ItemHeight;
                
                // Only render visible items
                if (itemBottom > 0 && itemTop < renderHeight)
                {
                    var itemBounds = new Rect(
                        BorderThickness + selectionInset, 
                        y, 
                        Bounds.Width - BorderThickness * 2 - scrollBarSpace - selectionInset * 2, 
                        ItemHeight);
                    
                    // Draw selection/hover background
                    if (i == _selectedIndex)
                    {
                        context.FillRectangle(SelectionBrush, itemBounds);
                    }
                    else if (i == _hoveredIndex && item.IsEnabled)
                    {
                        context.FillRectangle(HoverBrush, itemBounds);
                    }
                    
                    // Determine text color
                    IBrush textBrush;
                    if (!item.IsEnabled)
                    {
                        textBrush = DisabledForegroundBrush;
                    }
                    else if (i == _selectedIndex)
                    {
                        textBrush = Brushes.White;
                    }
                    else
                    {
                        textBrush = item.Foreground ?? ForegroundBrush;
                    }
                    
                    // Draw text
                    var formattedText = new FormattedText(
                        item.Text,
                        CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight,
                        typeface,
                        FontSize,
                        textBrush);
                    
                    // Center text vertically in item
                    var textY = y + (ItemHeight - formattedText.Height) / 2;
                    context.DrawText(formattedText, new Point(BorderThickness + ItemPadding, textY));
                }
                
                y += ItemHeight;
            }
        }
        
        // Draw scrollbar only if content exceeds visible area
        if (contentHeight > renderHeight && _maxScrollOffset > 0)
        {
            var scrollBarX = Bounds.Width - ScrollBarWidth - BorderThickness - 2;
            var scrollBarTrackHeight = renderHeight - BorderThickness * 2 - 4;
            var scrollBarTrackY = BorderThickness + 2;
            
            // Calculate thumb size proportional to visible content
            var visibleRatio = (renderHeight - BorderThickness * 2) / contentHeight;
            var thumbHeight = Math.Max(20, scrollBarTrackHeight * visibleRatio);
            var scrollRatio = _scrollOffset / _maxScrollOffset;
            var thumbY = scrollBarTrackY + (scrollBarTrackHeight - thumbHeight) * scrollRatio;
            
            // Determine scrollbar color based on state
            IBrush scrollBrush;
            if (_isDraggingScrollbar)
            {
                scrollBrush = new SolidColorBrush(Color.FromArgb(200, 100, 100, 100));
            }
            else if (_isScrollbarHovered)
            {
                scrollBrush = new SolidColorBrush(Color.FromArgb(150, 100, 100, 100));
            }
            else
            {
                scrollBrush = ScrollBarBrush;
            }
            
            // Draw scrollbar thumb
            var thumbBounds = new Rect(scrollBarX, thumbY, ScrollBarWidth, thumbHeight);
            var thumbGeometry = CreateRoundedRectGeometry(thumbBounds, new CornerRadius(ScrollBarWidth / 2));
            context.DrawGeometry(scrollBrush, null, thumbGeometry);
        }
    }
    
    private static StreamGeometry CreateRoundedRectGeometry(Rect rect, CornerRadius cornerRadius)
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            var topLeft = Math.Min(cornerRadius.TopLeft, Math.Min(rect.Width / 2, rect.Height / 2));
            var topRight = Math.Min(cornerRadius.TopRight, Math.Min(rect.Width / 2, rect.Height / 2));
            var bottomRight = Math.Min(cornerRadius.BottomRight, Math.Min(rect.Width / 2, rect.Height / 2));
            var bottomLeft = Math.Min(cornerRadius.BottomLeft, Math.Min(rect.Width / 2, rect.Height / 2));
            
            ctx.BeginFigure(new Point(rect.Left + topLeft, rect.Top), true);
            ctx.LineTo(new Point(rect.Right - topRight, rect.Top));
            ctx.ArcTo(new Point(rect.Right, rect.Top + topRight), new Size(topRight, topRight), 0, false, SweepDirection.Clockwise);
            ctx.LineTo(new Point(rect.Right, rect.Bottom - bottomRight));
            ctx.ArcTo(new Point(rect.Right - bottomRight, rect.Bottom), new Size(bottomRight, bottomRight), 0, false, SweepDirection.Clockwise);
            ctx.LineTo(new Point(rect.Left + bottomLeft, rect.Bottom));
            ctx.ArcTo(new Point(rect.Left, rect.Bottom - bottomLeft), new Size(bottomLeft, bottomLeft), 0, false, SweepDirection.Clockwise);
            ctx.LineTo(new Point(rect.Left, rect.Top + topLeft));
            ctx.ArcTo(new Point(rect.Left + topLeft, rect.Top), new Size(topLeft, topLeft), 0, false, SweepDirection.Clockwise);
            ctx.EndFigure(true);
        }
        return geometry;
    }
    
    protected override Size MeasureOverride(Size availableSize)
    {
        var contentHeight = _items.Count * ItemHeight + BorderThickness * 2;
        
        // Always size to content - never bigger than content needs
        double finalHeight;
        if (!double.IsNaN(Height))
        {
            // Explicit height set - use it but cap at content height
            finalHeight = Math.Min(Height, contentHeight);
        }
        else
        {
            // Size to content, capped at available space
            finalHeight = double.IsInfinity(availableSize.Height) 
                ? contentHeight 
                : Math.Min(contentHeight, availableSize.Height);
        }
        
        return new Size(
            double.IsInfinity(availableSize.Width) ? 200 : availableSize.Width,
            finalHeight
        );
    }
    
    protected override Size ArrangeOverride(Size finalSize)
    {
        // Calculate actual render height based on content
        var contentHeight = _items.Count * ItemHeight + BorderThickness * 2;
        _actualRenderHeight = Math.Min(finalSize.Height, contentHeight);
        
        UpdateScrollBounds();
        return finalSize; // Return the allocated size but we'll only render within _actualRenderHeight
    }
}

public class DosiListBoxSelectionChangedEventArgs : EventArgs
{
    public DosiListBoxItem? SelectedItem { get; }
    
    public DosiListBoxSelectionChangedEventArgs(DosiListBoxItem? selectedItem)
    {
        SelectedItem = selectedItem;
    }
    
    public override string ToString() => $"Selected: {SelectedItem?.Text ?? "None"}";
}

public class DosiListBoxItemEventArgs : EventArgs
{
    public DosiListBoxItem Item { get; }
    public int Index { get; }
    
    public DosiListBoxItemEventArgs(DosiListBoxItem item, int index)
    {
        Item = item;
        Index = index;
    }
    
    public override string ToString() => $"Item[{Index}]: {Item.Text}";
}