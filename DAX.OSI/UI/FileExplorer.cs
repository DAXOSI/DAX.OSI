using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using DOSI.Core.Accent;
using DOSI.Core.Controls;
using DOSI.Core.System;
using DOSI.Core.Users;
using DOSI.Core.Windowing;

namespace DAX.OSI.UI;

/// <summary>
/// Event args for when a project file is requested to be opened
/// </summary>
public class OpenProjectRequestedEventArgs : EventArgs
{
    public string ProjectPath { get; }
    
    public OpenProjectRequestedEventArgs(string projectPath)
    {
        ProjectPath = projectPath;
    }
}

public class FileExplorer : DosiWindow
{
    // UI Components
    private DosiTextBox? _addressBar;
    private DosiListBox? _fileListBox;
    private TextBlock? _statusBar;
    private StackPanel? _sidebarPanel;
    
    // State
    private string _currentPath;
    private readonly Stack<string> _backHistory = new();
    private readonly Stack<string> _forwardHistory = new();
    private readonly List<FileSystemItem> _currentItems = new();
    
    // Quick access paths
    private readonly List<QuickAccessItem> _quickAccessItems = new();
    
    // Icons (using Unicode symbols for simplicity)
    private const string FolderIcon = "📁";
    private const string FileIcon = "📄";
    private const string ImageIcon = "🖼️";
    private const string MusicIcon = "🎵";
    private const string VideoIcon = "🎬";
    private const string CodeIcon = "📝";
    private const string ArchiveIcon = "📦";
    private const string TextIcon = "📃";
    
    /// <summary>
    /// Event raised when a .csproj file is double-clicked and should be opened in DOSI IDE
    /// </summary>
    public event EventHandler<OpenProjectRequestedEventArgs>? OpenProjectRequested;
    
    public FileExplorer() : this(GetDefaultPath())
    {
    }
    
    public FileExplorer(string startPath)
    {
        WindowTitle = "File Explorer";
        Width = 900;
        Height = 600;
        
        _currentPath = startPath;
        
        // Initialize quick access items
        InitializeQuickAccess();
        
        // Build the UI
        BuildExplorerUi();
        
        // Navigate to the start path
        NavigateTo(_currentPath, addToHistory: false);
    }
    
    private static string GetDefaultPath()
    {
        var currentUser = UserManager.Instance.CurrentUser;
        if (currentUser != null)
        {
            var userPath = Path.Combine(SystemConfiguration.DosiRootPath, "Users", currentUser.Username);
            if (Directory.Exists(userPath))
                return userPath;
        }
        return SystemConfiguration.DosiRootPath;
    }
    
    private void InitializeQuickAccess()
    {
        _quickAccessItems.Clear();
        
        // Add DOSI root
        _quickAccessItems.Add(new QuickAccessItem("🏠", "DOSI", SystemConfiguration.DosiRootPath));
        
        // Add current user's folders if logged in
        var currentUser = UserManager.Instance.CurrentUser;
        if (currentUser != null)
        {
            var userRoot = Path.Combine(SystemConfiguration.DosiRootPath, "Users", currentUser.Username);
            _quickAccessItems.Add(new QuickAccessItem("👤", currentUser.Username, userRoot));
            
            var documentsPath = Path.Combine(userRoot, "Documents");
            if (Directory.Exists(documentsPath))
                _quickAccessItems.Add(new QuickAccessItem("📚", "Documents", documentsPath));
            
            var applicationsPath = Path.Combine(userRoot, "Applications");
            if (Directory.Exists(applicationsPath))
                _quickAccessItems.Add(new QuickAccessItem("📦", "Applications", applicationsPath));
        }
        
        // Add Users folder
        var usersPath = Path.Combine(SystemConfiguration.DosiRootPath, "Users");
        if (Directory.Exists(usersPath))
            _quickAccessItems.Add(new QuickAccessItem("👥", "Users", usersPath));
    }
    
    private void BuildExplorerUi()
    {
        var mainGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"),
            ColumnDefinitions = new ColumnDefinitions("180,*")
        };
        
        // Toolbar
        var toolbar = CreateToolbar();
        Grid.SetRow(toolbar, 0);
        Grid.SetColumnSpan(toolbar, 2);
        mainGrid.Children.Add(toolbar);
        
        // Address bar
        var addressPanel = CreateAddressBar();
        Grid.SetRow(addressPanel, 1);
        Grid.SetColumnSpan(addressPanel, 2);
        mainGrid.Children.Add(addressPanel);
        
        // Sidebar (Quick Access)
        var sidebar = CreateSidebar();
        Grid.SetRow(sidebar, 2);
        Grid.SetColumn(sidebar, 0);
        mainGrid.Children.Add(sidebar);
        
        // File list area
        var fileArea = CreateFileListArea();
        Grid.SetRow(fileArea, 2);
        Grid.SetColumn(fileArea, 1);
        mainGrid.Children.Add(fileArea);
        
        // Status bar
        var statusBarPanel = CreateStatusBar();
        Grid.SetRow(statusBarPanel, 3);
        Grid.SetColumnSpan(statusBarPanel, 2);
        mainGrid.Children.Add(statusBarPanel);
        
        WindowContent = mainGrid;
    }
    
    private Border CreateToolbar()
    {
        var toolbar = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(40, 40, 43)),
            Padding = new Thickness(8, 6)
        };
        
        var toolbarStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4
        };
        
        // Back button
        var backButton = CreateToolbarButton("◀", "Back", () => GoBack());
        toolbarStack.Children.Add(backButton);
        
        // Forward button
        var forwardButton = CreateToolbarButton("▶", "Forward", () => GoForward());
        toolbarStack.Children.Add(forwardButton);
        
        // Up button
        var upButton = CreateToolbarButton("▲", "Up", () => GoUp());
        toolbarStack.Children.Add(upButton);
        
        // Separator
        toolbarStack.Children.Add(CreateToolbarSeparator());
        
        // Refresh button
        var refreshButton = CreateToolbarButton("🔄", "Refresh", () => Refresh());
        toolbarStack.Children.Add(refreshButton);
        
        // Separator
        toolbarStack.Children.Add(CreateToolbarSeparator());
        
        // New folder button
        var newFolderButton = CreateToolbarButton("📁+", "New Folder", () => CreateNewFolder());
        toolbarStack.Children.Add(newFolderButton);
        
        toolbar.Child = toolbarStack;
        return toolbar;
    }
    
    private Button CreateToolbarButton(string icon, string tooltip, Action onClick)
    {
        var button = new Button
        {
            Content = icon,
            Width = 32,
            Height = 28,
            Background = Brushes.Transparent,
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            FontSize = 14,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        // Hover effects
        button.PointerEntered += (_, _) =>
        {
            button.Background = new SolidColorBrush(Color.FromRgb(60, 60, 65));
        };
        
        button.PointerExited += (_, _) =>
        {
            button.Background = Brushes.Transparent;
        };
        
        button.Click += (_, _) => onClick();
        
        ToolTip.SetTip(button, tooltip);
        
        return button;
    }
    
    private Border CreateToolbarSeparator()
    {
        return new Border
        {
            Width = 1,
            Background = new SolidColorBrush(Color.FromRgb(70, 70, 75)),
            Margin = new Thickness(6, 2)
        };
    }
    
    private Border CreateAddressBar()
    {
        var panel = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(50, 50, 53)),
            Padding = new Thickness(8, 6)
        };
        
        var addressGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto")
        };
        
        // Address/path textbox
        _addressBar = new DosiTextBox
        {
            Height = 28,
            Placeholder = "Enter path...",
            Background = new SolidColorBrush(Color.FromRgb(35, 35, 38)),
            Foreground = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(70, 70, 75))
        };
        
        _addressBar.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                var path = _addressBar.Text;
                if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
                {
                    NavigateTo(path);
                }
            }
        };
        
        Grid.SetColumn(_addressBar, 0);
        addressGrid.Children.Add(_addressBar);
        
        // Go button
        var goButton = new Button
        {
            Content = "Go",
            Width = 50,
            Height = 28,
            Background = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Margin = new Thickness(6, 0, 0, 0),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        goButton.Click += (_, _) =>
        {
            var path = _addressBar?.Text;
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            {
                NavigateTo(path);
            }
        };
        
        Grid.SetColumn(goButton, 1);
        addressGrid.Children.Add(goButton);
        
        panel.Child = addressGrid;
        return panel;
    }
    
    private Border CreateSidebar()
    {
        var sidebar = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(37, 37, 40)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(55, 55, 60)),
            BorderThickness = new Thickness(0, 0, 1, 0)
        };
        
        var sidebarContent = new DockPanel();
        
        // Quick Access header
        var header = new TextBlock
        {
            Text = "Quick Access",
            FontWeight = FontWeight.SemiBold,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180)),
            Padding = new Thickness(12, 10),
            Background = new SolidColorBrush(Color.FromRgb(45, 45, 48))
        };
        DockPanel.SetDock(header, Dock.Top);
        sidebarContent.Children.Add(header);
        
        // Quick access items
        _sidebarPanel = new StackPanel
        {
            Margin = new Thickness(0, 4, 0, 0)
        };
        
        RefreshSidebar();
        
        var scrollViewer = new ScrollViewer
        {
            Content = _sidebarPanel,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        
        sidebarContent.Children.Add(scrollViewer);
        sidebar.Child = sidebarContent;
        
        return sidebar;
    }
    
    private void RefreshSidebar()
    {
        if (_sidebarPanel == null) return;
        
        _sidebarPanel.Children.Clear();
        
        foreach (var item in _quickAccessItems)
        {
            var itemPanel = CreateQuickAccessItem(item);
            _sidebarPanel.Children.Add(itemPanel);
        }
    }
    
    private Border CreateQuickAccessItem(QuickAccessItem item)
    {
        var itemBorder = new Border
        {
            Background = Brushes.Transparent,
            Padding = new Thickness(12, 8),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8
        };
        
        // Icon
        var icon = new TextBlock
        {
            Text = item.Icon,
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center
        };
        content.Children.Add(icon);
        
        // Name
        var name = new TextBlock
        {
            Text = item.Name,
            FontSize = 13,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center
        };
        content.Children.Add(name);
        
        itemBorder.Child = content;
        
        // Hover effects
        itemBorder.PointerEntered += (_, _) =>
        {
            itemBorder.Background = new SolidColorBrush(Color.FromRgb(55, 55, 60));
        };
        
        itemBorder.PointerExited += (_, _) =>
        {
            itemBorder.Background = Brushes.Transparent;
        };
        
        // Click to navigate
        itemBorder.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(itemBorder).Properties.IsLeftButtonPressed)
            {
                if (Directory.Exists(item.Path))
                {
                    NavigateTo(item.Path);
                }
            }
        };
        
        return itemBorder;
    }
    
    private Border CreateFileListArea()
    {
        var area = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(30, 30, 33)),
            Margin = new Thickness(0)
        };
        
        _fileListBox = new DosiListBox
        {
            BackgroundBrush = new SolidColorBrush(Color.FromRgb(30, 30, 33)),
            ForegroundBrush = Brushes.White,
            BorderBrush = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Height = double.NaN // Auto height - size to content
        };
        
        _fileListBox.SelectionChanged += OnFileSelectionChanged;
        _fileListBox.DoubleTapped += OnFileDoubleClick;
        
        // Wrap in ScrollViewer to handle scrolling if content exceeds area
        var scrollViewer = new ScrollViewer
        {
            Content = _fileListBox,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        
        area.Child = scrollViewer;
        return area;
    }
    
    private Border CreateStatusBar()
    {
        var statusBar = new Border
        {
            Background = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary),
            Padding = new Thickness(10, 4)
        };
        
        _statusBar = new TextBlock
        {
            Foreground = Brushes.White,
            FontSize = 12,
            Text = "Ready"
        };
        
        statusBar.Child = _statusBar;
        
        // Update color on theme change
        AccentManager.Instance.ThemeChanged += (_, e) =>
        {
            statusBar.Background = new SolidColorBrush(e.Theme.Primary);
        };
        
        return statusBar;
    }
    
    #region Navigation
    
    private void NavigateTo(string path, bool addToHistory = true)
    {
        if (!Directory.Exists(path))
        {
            UpdateStatus($"Path not found: {path}");
            return;
        }
        
        try
        {
            // Add current path to back history if navigating to new location
            if (addToHistory && !string.IsNullOrEmpty(_currentPath) && _currentPath != path)
            {
                _backHistory.Push(_currentPath);
                _forwardHistory.Clear();
            }
            
            _currentPath = path;
            
            // Update address bar
            if (_addressBar != null)
            {
                _addressBar.Text = _currentPath;
            }
            
            // Refresh file list
            RefreshFileList();
            
            // Update window title
            var folderName = Path.GetFileName(_currentPath);
            if (string.IsNullOrEmpty(folderName))
                folderName = _currentPath;
            WindowTitle = $"{folderName} - File Explorer";
            
            UpdateStatus($"{_currentItems.Count} items");
        }
        catch (Exception ex)
        {
            UpdateStatus($"Error: {ex.Message}");
        }
    }
    
    private void RefreshFileList()
    {
        if (_fileListBox == null) return;
        
        _currentItems.Clear();
        _fileListBox.Items.Clear();
        
        try
        {
            var dirInfo = new DirectoryInfo(_currentPath);
            
            // Add directories first
            foreach (var dir in dirInfo.GetDirectories().OrderBy(d => d.Name))
            {
                try
                {
                    var item = new FileSystemItem
                    {
                        Name = dir.Name,
                        FullPath = dir.FullName,
                        IsDirectory = true,
                        Size = 0,
                        ModifiedDate = dir.LastWriteTime
                    };
                    _currentItems.Add(item);
                    
                    var listItem = new DosiListBoxItem
                    {
                        Text = $"{FolderIcon}  {dir.Name}",
                        Tag = item
                    };
                    _fileListBox.Items.Add(listItem);
                }
                catch
                {
                    // Skip inaccessible directories
                }
            }
            
            // Add files
            foreach (var file in dirInfo.GetFiles().OrderBy(f => f.Name))
            {
                try
                {
                    var item = new FileSystemItem
                    {
                        Name = file.Name,
                        FullPath = file.FullName,
                        IsDirectory = false,
                        Size = file.Length,
                        ModifiedDate = file.LastWriteTime,
                        Extension = file.Extension.ToLowerInvariant()
                    };
                    _currentItems.Add(item);
                    
                    var icon = GetFileIcon(item.Extension);
                    
                    var listItem = new DosiListBoxItem
                    {
                        Text = $"{icon}  {file.Name}",
                        Tag = item
                    };
                    _fileListBox.Items.Add(listItem);
                }
                catch
                {
                    // Skip inaccessible files
                }
            }
        }
        catch (Exception ex)
        {
            UpdateStatus($"Error loading directory: {ex.Message}");
        }
    }
    
    private void GoBack()
    {
        if (_backHistory.Count > 0)
        {
            _forwardHistory.Push(_currentPath);
            var previousPath = _backHistory.Pop();
            NavigateTo(previousPath, addToHistory: false);
        }
    }
    
    private void GoForward()
    {
        if (_forwardHistory.Count > 0)
        {
            _backHistory.Push(_currentPath);
            var nextPath = _forwardHistory.Pop();
            NavigateTo(nextPath, addToHistory: false);
        }
    }
    
    private void GoUp()
    {
        var parentPath = Directory.GetParent(_currentPath)?.FullName;
        if (!string.IsNullOrEmpty(parentPath) && Directory.Exists(parentPath))
        {
            NavigateTo(parentPath);
        }
    }
    
    private void Refresh()
    {
        NavigateTo(_currentPath, addToHistory: false);
        UpdateStatus("Refreshed");
    }
    
    #endregion
    
    #region File Operations
    
    private void CreateNewFolder()
    {
        ShowNewFolderDialog();
    }
    
    private void ShowNewFolderDialog()
    {
        // Create dialog overlay
        var overlay = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(180, 0, 0, 0)),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        
        // Dialog panel
        var dialog = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(45, 45, 48)),
            BorderBrush = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(20),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 350
        };
        
        var dialogContent = new StackPanel { Spacing = 12 };
        
        // Title
        var title = new TextBlock
        {
            Text = "Create New Folder",
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        dialogContent.Children.Add(title);
        
        // Folder name input
        var nameInput = new DosiTextBox
        {
            Height = 30,
            Placeholder = "Folder name...",
            Background = new SolidColorBrush(Color.FromRgb(35, 35, 38)),
            Foreground = Brushes.White
        };
        dialogContent.Children.Add(nameInput);
        
        // Buttons
        var buttonsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 8, 0, 0)
        };
        
        var cancelButton = new Button
        {
            Content = "Cancel",
            Background = new SolidColorBrush(Color.FromRgb(60, 60, 65)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(16, 6),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        var createButton = new Button
        {
            Content = "Create",
            Background = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(16, 6),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        buttonsPanel.Children.Add(cancelButton);
        buttonsPanel.Children.Add(createButton);
        dialogContent.Children.Add(buttonsPanel);
        
        dialog.Child = dialogContent;
        overlay.Child = dialog;
        
        // Add overlay to window content
        if (WindowContent is Grid mainGrid)
        {
            Grid.SetRowSpan(overlay, 4);
            Grid.SetColumnSpan(overlay, 2);
            mainGrid.Children.Add(overlay);
        }
        
        nameInput.Focus();
        
        // Event handlers
        cancelButton.Click += (_, _) =>
        {
            if (WindowContent is Grid grid)
                grid.Children.Remove(overlay);
        };
        
        createButton.Click += (_, _) =>
        {
            var folderName = nameInput.Text.Trim();
            if (!string.IsNullOrEmpty(folderName))
            {
                try
                {
                    var newPath = Path.Combine(_currentPath, folderName);
                    if (!Directory.Exists(newPath))
                    {
                        Directory.CreateDirectory(newPath);
                        Refresh();
                        UpdateStatus($"Created folder: {folderName}");
                    }
                    else
                    {
                        UpdateStatus("Folder already exists");
                    }
                }
                catch (Exception ex)
                {
                    UpdateStatus($"Error: {ex.Message}");
                }
            }
            
            if (WindowContent is Grid grid)
                grid.Children.Remove(overlay);
        };
        
        nameInput.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
                createButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            else if (e.Key == Key.Escape)
                cancelButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        };
    }
    
    #endregion
    
    #region Event Handlers
    
    private void OnFileSelectionChanged(object? sender, EventArgs e)
    {
        var selectedItem = _fileListBox?.SelectedItem;
        if (selectedItem?.Tag is FileSystemItem fsItem)
        {
            if (fsItem.IsDirectory)
            {
                UpdateStatus($"Folder: {fsItem.Name} | Modified: {fsItem.ModifiedDate:g}");
            }
            else
            {
                UpdateStatus($"{fsItem.Name} - {FormatFileSize(fsItem.Size)} | Modified: {fsItem.ModifiedDate:g}");
            }
        }
    }
    
    private void OnFileDoubleClick(object? sender, EventArgs e)
    {
        var selectedItem = _fileListBox?.SelectedItem;
        if (selectedItem?.Tag is FileSystemItem fsItem)
        {
            if (fsItem.IsDirectory)
            {
                NavigateTo(fsItem.FullPath);
            }
            else
            {
                // Check if it's a .csproj file - open in DOSI IDE
                if (fsItem.Extension == ".csproj")
                {
                    UpdateStatus($"Opening project: {fsItem.Name}");
                    OpenProjectRequested?.Invoke(this, new OpenProjectRequestedEventArgs(fsItem.FullPath));
                }
                else
                {
                    // Could open file with associated application
                    UpdateStatus($"Opening: {fsItem.Name}");
                }
            }
        }
    }
    
    #endregion
    
    #region Helpers
    
    private void UpdateStatus(string message)
    {
        if (_statusBar != null)
        {
            _statusBar.Text = message;
        }
    }
    
    private static string GetFileIcon(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".ico" => ImageIcon,
            ".mp3" or ".wav" or ".ogg" or ".flac" or ".aac" => MusicIcon,
            ".mp4" or ".avi" or ".mkv" or ".mov" or ".wmv" => VideoIcon,
            ".cs" or ".js" or ".ts" or ".py" or ".java" or ".cpp" or ".h" or ".json" or ".xml" => CodeIcon,
            ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => ArchiveIcon,
            ".txt" or ".md" or ".log" => TextIcon,
            _ => FileIcon
        };
    }
    
    private static string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        int order = 0;
        double size = bytes;
        
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        
        return $"{size:0.##} {sizes[order]}";
    }
    
    #endregion
}

#region Supporting Classes

internal class FileSystemItem
{
    public string Name { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public bool IsDirectory { get; set; }
    public long Size { get; set; }
    public DateTime ModifiedDate { get; set; }
    public string Extension { get; set; } = string.Empty;
}

internal class QuickAccessItem
{
    public string Icon { get; }
    public string Name { get; }
    public string Path { get; }
    
    public QuickAccessItem(string icon, string name, string path)
    {
        Icon = icon;
        Name = name;
        Path = path;
    }
}

#endregion

