using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DOSI.Core.Accent;
using DOSI.Core.Controls;
using DOSI.Core.System;
using DOSI.Core.Users;
using DOSI.Core.Windowing;

namespace DAX.OSI.UI;

public class AccentChanger : DosiWindow
{
    private readonly DosiListBox _accentListBox;
    private readonly Border _previewCircle;
    private readonly TextBlock _themeNameText;
    private readonly Border _primarySwatch;
    private readonly Border _secondarySwatch;
    private readonly Border _lightSwatch;
    private readonly Border _darkSwatch;
    private Button? _applyButton;
    
    public AccentChanger()
    {
        WindowTitle = "Accent Changer";
        Width = 480;
        Height = 520;
        
        // Main layout - two columns
        var mainGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,190"),
            Margin = new Thickness(0)
        };
        
        // === LEFT PANEL - Theme List ===
        var leftPanel = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(20, 0, 0, 0)),
            Padding = new Thickness(10)
        };
        
        var leftGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*")
        };
        
        var listHeader = new TextBlock
        {
            Text = "Available Themes",
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(70, 70, 70)),
            Margin = new Thickness(4, 0, 0, 8)
        };
        Grid.SetRow(listHeader, 0);
        
        _accentListBox = new DosiListBox
        {
            VerticalAlignment = VerticalAlignment.Top,
            Height = 400 // Explicit height to make it taller
        };
        Grid.SetRow(_accentListBox, 1);
        
        foreach (var themeName in AccentManager.Instance.GetAvailableThemes())
        {
            var theme = AccentManager.Instance.GetTheme(themeName);
            if (theme != null)
            {
                var item = new DosiListBoxItem(themeName, theme);
                _accentListBox.AddItem(item);
                
                if (themeName == AccentManager.Instance.CurrentTheme.Name)
                {
                    _accentListBox.SelectedItem = item;
                }
            }
        }
        
        _accentListBox.SelectionChanged += OnAccentSelectionChanged;
        
        leftGrid.Children.Add(listHeader);
        leftGrid.Children.Add(_accentListBox);
        
        leftPanel.Child = leftGrid;
        Grid.SetColumn(leftPanel, 0);
        
        // === RIGHT PANEL - Preview ===
        var rightPanel = new Border
        {
            Padding = new Thickness(14),
            Background = new SolidColorBrush(Color.FromArgb(10, 255, 255, 255))
        };
        
        var rightGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,*,Auto")
        };
        
        // Theme name
        _themeNameText = new TextBlock
        {
            Text = AccentManager.Instance.CurrentTheme.Name,
            FontSize = 22,
            FontWeight = FontWeight.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(50, 50, 50)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 10)
        };
        Grid.SetRow(_themeNameText, 0);
        
        // Large preview circle
        _previewCircle = new Border
        {
            Width = 80,
            Height = 80,
            CornerRadius = new CornerRadius(40),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 10),
            BoxShadow = new BoxShadows(new BoxShadow
            {
                OffsetX = 0,
                OffsetY = 3,
                Blur = 10,
                Color = Color.FromArgb(60, 0, 0, 0)
            })
        };
        Grid.SetRow(_previewCircle, 1);
        
        // Color palette label
        var paletteLabel = new TextBlock
        {
            Text = "Color Palette",
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(130, 130, 130)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 4)
        };
        Grid.SetRow(paletteLabel, 2);
        
        // Color swatches 2x2 grid
        var swatchGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Width = 150,
            Margin = new Thickness(0, 0, 0, 0)
        };
        
        _primarySwatch = CreateSwatch("Primary", 0, 0);
        _secondarySwatch = CreateSwatch("Secondary", 0, 1);
        _lightSwatch = CreateSwatch("Light", 1, 0);
        _darkSwatch = CreateSwatch("Dark", 1, 1);
        
        swatchGrid.Children.Add(_primarySwatch);
        swatchGrid.Children.Add(_secondarySwatch);
        swatchGrid.Children.Add(_lightSwatch);
        swatchGrid.Children.Add(_darkSwatch);
        Grid.SetRow(swatchGrid, 3);
        
        // Buttons at bottom
        var buttonPanel = new StackPanel
        {
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 10, 0, 0)
        };
        
        _applyButton = CreateButton("Apply Theme", true);
        _applyButton.Click += OnApplyClick;
        
        var closeButton = CreateButton("Close", false);
        closeButton.Click += OnCancelClick;
        
        buttonPanel.Children.Add(_applyButton);
        buttonPanel.Children.Add(closeButton);
        Grid.SetRow(buttonPanel, 5);
        
        rightGrid.Children.Add(_themeNameText);
        rightGrid.Children.Add(_previewCircle);
        rightGrid.Children.Add(paletteLabel);
        rightGrid.Children.Add(swatchGrid);
        rightGrid.Children.Add(buttonPanel);
        
        rightPanel.Child = rightGrid;
        Grid.SetColumn(rightPanel, 1);
        mainGrid.Children.Add(leftPanel);
        mainGrid.Children.Add(rightPanel);
        
        WindowContent = mainGrid;
        
        // Initial preview
        UpdatePreview(AccentManager.Instance.CurrentTheme);
    }
    
    private Border CreateSwatch(string label, int row, int col)
    {
        var container = new Border
        {
            Margin = new Thickness(3),
            CornerRadius = new CornerRadius(6),
            ClipToBounds = true,
            BoxShadow = new BoxShadows(new BoxShadow
            {
                OffsetX = 0,
                OffsetY = 1,
                Blur = 3,
                Color = Color.FromArgb(30, 0, 0, 0)
            })
        };
        
        var stack = new StackPanel();
        
        var colorArea = new Border
        {
            Height = 32,
            CornerRadius = new CornerRadius(6, 6, 0, 0)
        };
        
        var labelBg = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
            CornerRadius = new CornerRadius(0, 0, 6, 6),
            Padding = new Thickness(0, 3, 0, 3)
        };
        
        var labelText = new TextBlock
        {
            Text = label,
            FontSize = 9,
            Foreground = new SolidColorBrush(Color.FromRgb(90, 90, 90)),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        
        labelBg.Child = labelText;
        stack.Children.Add(colorArea);
        stack.Children.Add(labelBg);
        container.Child = stack;
        container.Tag = colorArea;
        
        Grid.SetRow(container, row);
        Grid.SetColumn(container, col);
        
        return container;
    }
    
    private Button CreateButton(string text, bool isPrimary)
    {
        var button = new Button
        {
            Content = text,
            Height = 34,
            FontSize = 13,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = isPrimary
                ? new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary)
                : new SolidColorBrush(Color.FromRgb(90, 90, 90)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(6)
        };
        
        button.PointerEntered += (_, _) =>
        {
            if (button.Background is SolidColorBrush brush)
            {
                var c = brush.Color;
                button.Background = new SolidColorBrush(Color.FromRgb(
                    (byte)Math.Min(255, c.R + 20),
                    (byte)Math.Min(255, c.G + 20),
                    (byte)Math.Min(255, c.B + 20)));
            }
        };
        
        button.PointerExited += (_, _) =>
        {
            button.Background = isPrimary
                ? new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary)
                : new SolidColorBrush(Color.FromRgb(90, 90, 90));
        };
        
        return button;
    }
    
    private void OnAccentSelectionChanged(object? sender, DosiListBoxSelectionChangedEventArgs e)
    {
        if (e.SelectedItem?.Tag is AccentTheme theme)
        {
            UpdatePreview(theme);
        }
    }
    
    private void UpdatePreview(AccentTheme theme)
    {
        _themeNameText.Text = theme.Name;
        _previewCircle.Background = new SolidColorBrush(theme.Primary);
        
        UpdateSwatch(_primarySwatch, theme.Primary);
        UpdateSwatch(_secondarySwatch, theme.Secondary);
        UpdateSwatch(_lightSwatch, theme.Light);
        UpdateSwatch(_darkSwatch, theme.Dark);
    }
    
    private void UpdateSwatch(Border container, Color color)
    {
        if (container.Tag is Border colorArea)
        {
            colorArea.Background = new SolidColorBrush(color);
        }
    }
    
    private void OnApplyClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_accentListBox.SelectedItem?.Tag is AccentTheme theme)
        {
            // Apply the theme visually
            AccentManager.Instance.SetTheme(theme.Name);
            
            // Check if a user is logged in
            var currentUser = UserManager.Instance.CurrentUser;
            
            if (currentUser != null)
            {
                // User is logged in - save to user's profile
                currentUser.ProfileAccent = theme.Name;
                UserManager.Instance.SaveUser(currentUser);
            }
            else
            {
                // No user logged in - save to SystemSettings.json as defaultAccent
                var settings = SystemConfiguration.LoadSettings();
                settings.DefaultAccent = theme.Name;
                SystemConfiguration.SaveSettings(settings);
            }
            
            // Update apply button color
            if (_applyButton != null)
            {
                _applyButton.Background = new SolidColorBrush(theme.Primary);
            }
        }
    }
    
    private void OnCancelClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        CloseWindow();
    }
}