using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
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

namespace DAX.OSI.DefaultApplications.DOSIIDE;

/// <summary>
/// DOSI IDE - A simple IDE for creating, editing, compiling, and running DOSI applications.
/// </summary>
public class DosiIde : DosiWindow
{
    // IDE Components
    private DosiCodeEditor? _codeEditor;
    private DosiListBox? _projectExplorer;
    private TextBlock? _statusBar;
    private TextBlock? _outputPanel;
    private ScrollViewer? _outputScrollViewer;
    
    // Project state
    private string? _currentProjectPath;
    private string? _currentFilePath;
    private bool _hasUnsavedChanges;
    private DosiProject? _currentProject;
    
    // IDE folder path - dynamically set based on current user
    private readonly string _ideProjectsPath;
    
    public DosiIde()
    {
        WindowTitle = "DOSI IDE";
        Width = 1000;
        Height = 700;
        
        // Set IDE projects path based on current user
        _ideProjectsPath = GetUserIdeProjectsPath();
        
        // Ensure IDE folders exist
        EnsureIdeFoldersExist();
        
        // Build the IDE UI
        BuildIdeUi();
        
        // Show welcome screen instead of auto-creating a project
        ShowWelcomeScreen();
    }
    
    private static string GetUserIdeProjectsPath()
    {
        var currentUser = UserManager.Instance.CurrentUser;
        if (currentUser != null)
        {
            // Use user's folder: DOSI/Users/{username}/IDE/Projects
            return Path.Combine(SystemConfiguration.DosiRootPath, "Users", currentUser.Username, "IDE", "Projects");
        }
        
        // Fallback to default user folder if no user logged in
        return Path.Combine(SystemConfiguration.DosiRootPath, "Users", "DefaultUser", "IDE", "Projects");
    }
    
    private void EnsureIdeFoldersExist()
    {
        // Get the IDE folder (parent of Projects)
        var idePath = Path.GetDirectoryName(_ideProjectsPath);
        if (idePath != null && !Directory.Exists(idePath))
            Directory.CreateDirectory(idePath);
        
        if (!Directory.Exists(_ideProjectsPath))
            Directory.CreateDirectory(_ideProjectsPath);
    }
    
    private void BuildIdeUi()
    {
        var mainGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto,150,Auto"),
            ColumnDefinitions = new ColumnDefinitions("200,*")
        };
        
        // Menu bar
        var menuBar = CreateMenuBar();
        Grid.SetRow(menuBar, 0);
        Grid.SetColumnSpan(menuBar, 2);
        mainGrid.Children.Add(menuBar);
        
        // Project Explorer (left panel)
        var explorerPanel = CreateProjectExplorer();
        Grid.SetRow(explorerPanel, 1);
        Grid.SetColumn(explorerPanel, 0);
        mainGrid.Children.Add(explorerPanel);
        
        // Code Editor (main area)
        var editorPanel = CreateCodeEditor();
        Grid.SetRow(editorPanel, 1);
        Grid.SetColumn(editorPanel, 1);
        mainGrid.Children.Add(editorPanel);
        
        // Splitter
        var splitter = new GridSplitter
        {
            Height = 5,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = new SolidColorBrush(Color.FromRgb(60, 60, 60))
        };
        Grid.SetRow(splitter, 2);
        Grid.SetColumnSpan(splitter, 2);
        mainGrid.Children.Add(splitter);
        
        // Output Panel
        var outputPanel = CreateOutputPanel();
        Grid.SetRow(outputPanel, 3);
        Grid.SetColumnSpan(outputPanel, 2);
        mainGrid.Children.Add(outputPanel);
        
        // Status Bar
        var statusBar = CreateStatusBar();
        Grid.SetRow(statusBar, 4);
        Grid.SetColumnSpan(statusBar, 2);
        mainGrid.Children.Add(statusBar);
        
        WindowContent = mainGrid;
    }
    
    private Border CreateMenuBar()
    {
        var menuBar = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(45, 45, 48)),
            Padding = new Thickness(5)
        };
        
        var menuStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 5
        };
        
        // File menu buttons
        menuStack.Children.Add(CreateMenuButton("New", "Ctrl+N", NewProject));
        menuStack.Children.Add(CreateMenuButton("Open", "Ctrl+O", OpenProject));
        menuStack.Children.Add(CreateMenuButton("Save", "Ctrl+S", SaveProject));
        menuStack.Children.Add(CreateMenuSeparator());
        menuStack.Children.Add(CreateMenuButton("Build", "F6", BuildProject));
        menuStack.Children.Add(CreateMenuButton("Run", "F5", RunProject));
        menuStack.Children.Add(CreateMenuButton("Publish", "Ctrl+P", PublishProject));
        menuStack.Children.Add(CreateMenuSeparator());
        menuStack.Children.Add(CreateMenuButton("New File", "", AddNewFile));
        
        menuBar.Child = menuStack;
        return menuBar;
    }
    
    private Button CreateMenuButton(string text, string shortcut, Action action)
    {
        var content = string.IsNullOrEmpty(shortcut) ? text : $"{text} ({shortcut})";
        var button = new Button
        {
            Content = content,
            Background = Brushes.Transparent,
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(10, 5),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        button.Click += (_, _) => action();
        
        button.PointerEntered += (_, _) =>
        {
            button.Background = new SolidColorBrush(Color.FromRgb(62, 62, 66));
        };
        
        button.PointerExited += (_, _) =>
        {
            button.Background = Brushes.Transparent;
        };
        
        return button;
    }
    
    private Border CreateMenuSeparator()
    {
        return new Border
        {
            Width = 1,
            Background = new SolidColorBrush(Color.FromRgb(80, 80, 80)),
            Margin = new Thickness(5, 0)
        };
    }
    
    private Border CreateProjectExplorer()
    {
        var panel = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(37, 37, 38)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(60, 60, 60)),
            BorderThickness = new Thickness(0, 0, 1, 0)
        };
        
        var stack = new DockPanel();
        
        // Header
        var header = new TextBlock
        {
            Text = "Project Explorer",
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            Padding = new Thickness(10, 8),
            Background = new SolidColorBrush(Color.FromRgb(45, 45, 48))
        };
        DockPanel.SetDock(header, Dock.Top);
        stack.Children.Add(header);
        
        // Project tree/list
        _projectExplorer = new DosiListBox
        {
            BackgroundBrush = new SolidColorBrush(Color.FromRgb(37, 37, 38)),
            ForegroundBrush = Brushes.White
        };
        _projectExplorer.SelectionChanged += OnProjectFileSelected;
        stack.Children.Add(_projectExplorer);
        
        panel.Child = stack;
        return panel;
    }
    
    // Editor panel for welcome screen overlay
    private Grid? _editorPanel;
    
    private Grid CreateCodeEditor()
    {
        _editorPanel = new Grid
        {
            Background = new SolidColorBrush(Color.FromRgb(30, 30, 30))
        };
        
        _codeEditor = new DosiCodeEditor
        {
            SyntaxHighlighting = true,
            ShowLineNumbers = true
        };
        
        _codeEditor.TextChanged += (_, _) =>
        {
            _hasUnsavedChanges = true;
            UpdateWindowTitle();
        };
        
        _codeEditor.CursorPositionChanged += (_, _) =>
        {
            UpdateStatusBar();
        };
        
        _editorPanel.Children.Add(_codeEditor);
        return _editorPanel;
    }
    
    private Border CreateOutputPanel()
    {
        var panel = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(30, 30, 30)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(60, 60, 60)),
            BorderThickness = new Thickness(0, 1, 0, 0)
        };
        
        var stack = new DockPanel();
        
        // Header
        var header = new TextBlock
        {
            Text = "Output",
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            Padding = new Thickness(10, 5),
            Background = new SolidColorBrush(Color.FromRgb(45, 45, 48))
        };
        DockPanel.SetDock(header, Dock.Top);
        stack.Children.Add(header);
        
        // Output text
        _outputScrollViewer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        
        _outputPanel = new TextBlock
        {
            Foreground = Brushes.LightGray,
            FontFamily = new FontFamily("Consolas, Courier New, monospace"),
            FontSize = 12,
            Padding = new Thickness(10),
            TextWrapping = TextWrapping.Wrap
        };
        
        _outputScrollViewer.Content = _outputPanel;
        stack.Children.Add(_outputScrollViewer);
        
        panel.Child = stack;
        return panel;
    }
    
    private Border CreateStatusBar()
    {
        var statusBar = new Border
        {
            Background = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary),
            Padding = new Thickness(10, 3)
        };
        
        _statusBar = new TextBlock
        {
            Foreground = Brushes.White,
            FontSize = 12,
            Text = "Ready"
        };
        
        statusBar.Child = _statusBar;
        
        // Update status bar color on theme change
        AccentManager.Instance.ThemeChanged += (_, e) =>
        {
            statusBar.Background = new SolidColorBrush(e.Theme.Primary);
        };
        
        return statusBar;
    }
    
    private void UpdateStatusBar()
    {
        if (_statusBar != null && _codeEditor != null)
        {
            _statusBar.Text = $"Line {_codeEditor.CurrentLine}, Column {_codeEditor.CurrentColumn} | Lines: {_codeEditor.LineCount}";
        }
    }
    
    private void UpdateWindowTitle()
    {
        var title = "DOSI IDE";
        if (_currentProject != null)
        {
            title = $"{_currentProject.Name} - DOSI IDE";
        }
        if (_hasUnsavedChanges)
        {
            title = "* " + title;
        }
        WindowTitle = title;
    }
    
    private void OnProjectFileSelected(object? sender, EventArgs e)
    {
        var selectedItem = _projectExplorer?.SelectedItem;
        if (selectedItem == null) return;
        if (_currentProjectPath == null) return;
        
        var fileName = selectedItem.Text;
        var filePath = Path.Combine(_currentProjectPath, fileName);
        if (File.Exists(filePath))
        {
            LoadFile(filePath);
        }
    }
    
    private void LoadFile(string filePath)
    {
        try
        {
            var content = File.ReadAllText(filePath);
            if (_codeEditor != null)
            {
                _codeEditor.Text = content;
            }
            _currentFilePath = filePath;
            _hasUnsavedChanges = false;
            UpdateWindowTitle();
            WriteOutput($"Loaded: {Path.GetFileName(filePath)}");
        }
        catch (Exception ex)
        {
            WriteOutput($"Error loading file: {ex.Message}", true);
        }
    }
    
    private void WriteOutput(string message, bool isError = false)
    {
        if (_outputPanel == null) return;
        
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        var prefix = isError ? "[ERROR]" : "[INFO]";
        var newText = $"[{timestamp}] {prefix} {message}";
        
        if (string.IsNullOrEmpty(_outputPanel.Text))
        {
            _outputPanel.Text = newText;
        }
        else
        {
            _outputPanel.Text = _outputPanel.Text + Environment.NewLine + newText;
        }
        
        // Auto-scroll to bottom
        _outputScrollViewer?.ScrollToEnd();
    }
    
    private void ClearOutput()
    {
        if (_outputPanel != null)
        {
            _outputPanel.Text = string.Empty;
        }
    }
    
    private void ShowWelcomeScreen()
    {
        if (_codeEditor == null) return;
        
        // Hide the code editor and show a welcome panel
        _codeEditor.IsVisible = false;
        
        // Set welcome message in output
        WriteOutput("Welcome to DOSI IDE!");
        WriteOutput("Use 'New' (Ctrl+N) to create a new project");
        WriteOutput("Use 'Open' (Ctrl+O) to open an existing project");
        
        // Create welcome content to display in the editor area
        var welcomePanel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 20
        };
        
        // Title
        var title = new TextBlock
        {
            Text = "Welcome to DOSI IDE",
            FontSize = 28,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        welcomePanel.Children.Add(title);
        
        // Subtitle
        var subtitle = new TextBlock
        {
            Text = "Create and run DOSI applications",
            FontSize = 14,
            Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180)),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        welcomePanel.Children.Add(subtitle);
        
        // Spacer
        welcomePanel.Children.Add(new Border { Height = 20 });
        
        // Buttons panel
        var buttonsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 15
        };
        
        // New Project button
        var newButton = CreateWelcomeButton("New Project", "Create a new DOSI application", () =>
        {
            HideWelcomeScreen();
            NewProject();
        });
        buttonsPanel.Children.Add(newButton);
        
        // Open Project button
        var openButton = CreateWelcomeButton("Open Project", "Open an existing project", () =>
        {
            HideWelcomeScreen();
            OpenProject();
        });
        buttonsPanel.Children.Add(openButton);
        
        welcomePanel.Children.Add(buttonsPanel);
        
        // Recent projects section (if any exist)
        var recentProjects = GetRecentProjects();
        if (recentProjects.Count > 0)
        {
            welcomePanel.Children.Add(new Border { Height = 30 });
            
            var recentTitle = new TextBlock
            {
                Text = "Recent Projects",
                FontSize = 16,
                FontWeight = FontWeight.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            };
            welcomePanel.Children.Add(recentTitle);
            
            var recentList = new StackPanel
            {
                Spacing = 5,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            
            foreach (var project in recentProjects.Take(5))
            {
                var projectButton = new Button
                {
                    Content = Path.GetFileName(project),
                    Background = new SolidColorBrush(Color.FromRgb(50, 50, 55)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(20, 8),
                    MinWidth = 250,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Cursor = new Cursor(StandardCursorType.Hand)
                };
                
                var projectPath = project;
                projectButton.Click += (_, _) =>
                {
                    HideWelcomeScreen();
                    LoadProjectFromPath(projectPath);
                };
                
                projectButton.PointerEntered += (_, _) =>
                {
                    projectButton.Background = new SolidColorBrush(Color.FromRgb(70, 70, 75));
                };
                
                projectButton.PointerExited += (_, _) =>
                {
                    projectButton.Background = new SolidColorBrush(Color.FromRgb(50, 50, 55));
                };
                
                recentList.Children.Add(projectButton);
            }
            
            welcomePanel.Children.Add(recentList);
        }
        
        // Store reference to welcome panel for later removal
        _welcomePanel = welcomePanel;
        
        // Add welcome panel to the editor panel (Grid allows multiple children)
        if (_editorPanel != null)
        {
            _editorPanel.Children.Add(welcomePanel);
        }
    }
    
    private Panel? _welcomePanel;
    
    private void HideWelcomeScreen()
    {
        if (_codeEditor != null)
        {
            _codeEditor.IsVisible = true;
        }
        
        if (_welcomePanel != null && _editorPanel != null)
        {
            _editorPanel.Children.Remove(_welcomePanel);
            _welcomePanel = null;
        }
    }
    
    private Button CreateWelcomeButton(string title, string description, Action onClick)
    {
        var content = new StackPanel
        {
            Spacing = 5
        };
        
        content.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 14,
            FontWeight = FontWeight.SemiBold,
            Foreground = Brushes.White
        });
        
        content.Children.Add(new TextBlock
        {
            Text = description,
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180))
        });
        
        var button = new Button
        {
            Content = content,
            Background = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(25, 15),
            MinWidth = 180,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        button.Click += (_, _) => onClick();
        
        var normalBg = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary);
        var hoverBg = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Light);
        
        button.PointerEntered += (_, _) => button.Background = hoverBg;
        button.PointerExited += (_, _) => button.Background = normalBg;
        
        return button;
    }
    
    private List<string> GetRecentProjects()
    {
        var projects = new List<string>();
        
        try
        {
            if (Directory.Exists(_ideProjectsPath))
            {
                var directories = Directory.GetDirectories(_ideProjectsPath)
                    .Where(d => File.Exists(Path.Combine(d, "project.json")))
                    .OrderByDescending(d => Directory.GetLastWriteTime(d))
                    .ToList();
                
                projects.AddRange(directories);
            }
        }
        catch
        {
            // Ignore errors when listing projects
        }
        
        return projects;
    }
    
    private void LoadProjectFromPath(string projectPath)
    {
        try
        {
            var projectFilePath = Path.Combine(projectPath, "project.json");
            
            if (!File.Exists(projectFilePath))
            {
                WriteOutput("No project.json found in selected folder", true);
                return;
            }
            
            var json = File.ReadAllText(projectFilePath);
            _currentProject = JsonSerializer.Deserialize<DosiProject>(json);
            _currentProjectPath = projectPath;
            
            RefreshProjectExplorer();
            
            // Load main file if exists
            if (_currentProject?.MainFile != null)
            {
                var mainFilePath = Path.Combine(projectPath, _currentProject.MainFile);
                if (File.Exists(mainFilePath))
                {
                    LoadFile(mainFilePath);
                }
            }
            
            WriteOutput($"Opened project: {_currentProject?.Name}");
            UpdateWindowTitle();
        }
        catch (Exception ex)
        {
            WriteOutput($"Error opening project: {ex.Message}", true);
        }
    }
    
    /// <summary>
    /// Loads a project from a .csproj file path.
    /// Used when opening a project from File Explorer by double-clicking a .csproj file.
    /// </summary>
    public void LoadProjectFromCsproj(string csprojPath)
    {
        try
        {
            if (!File.Exists(csprojPath))
            {
                WriteOutput($"File not found: {csprojPath}", true);
                return;
            }
            
            // Get the project folder (parent of .csproj file)
            var projectFolder = Path.GetDirectoryName(csprojPath);
            if (string.IsNullOrEmpty(projectFolder))
            {
                WriteOutput("Could not determine project folder", true);
                return;
            }
            
            // Check if project.json exists
            var projectJsonPath = Path.Combine(projectFolder, "project.json");
            if (File.Exists(projectJsonPath))
            {
                // Load using existing method
                LoadProjectFromPath(projectFolder);
                return;
            }
            
            // If no project.json, create one based on the .csproj file
            var projectName = Path.GetFileNameWithoutExtension(csprojPath);
            
            // Create a new DosiProject
            _currentProject = new DosiProject
            {
                Name = projectName,
                Version = "1.0.0",
                Author = UserManager.Instance.CurrentUser?.Username ?? "Unknown",
                MainFile = $"{projectName}.cs"
            };
            _currentProjectPath = projectFolder;
            
            // Find all .cs files in the project folder
            var csFiles = Directory.GetFiles(projectFolder, "*.cs", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileName)
                .Where(f => f != null)
                .Cast<string>()
                .ToList();
            
            _currentProject.Files = csFiles;
            
            // Save the project.json for future use
            var projectJson = JsonSerializer.Serialize(_currentProject, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(projectJsonPath, projectJson);
            
            RefreshProjectExplorer();
            
            // Load the main file if it exists
            var mainFilePath = Path.Combine(projectFolder, _currentProject.MainFile);
            if (File.Exists(mainFilePath))
            {
                LoadFile(mainFilePath);
            }
            else if (csFiles.Count > 0)
            {
                // Load the first .cs file found
                var firstFile = Path.Combine(projectFolder, csFiles[0]);
                if (File.Exists(firstFile))
                {
                    LoadFile(firstFile);
                }
            }
            
            WriteOutput($"Opened project: {_currentProject.Name}");
            UpdateWindowTitle();
        }
        catch (Exception ex)
        {
            WriteOutput($"Error opening project from .csproj: {ex.Message}", true);
        }
    }
    
    #region Project Operations
    
    private void NewProject()
    {
        // Show a dialog to get the project name from the user
        ShowNewProjectDialog();
    }
    
    private void ShowNewProjectDialog()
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
            Padding = new Thickness(25),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 400
        };
        
        var dialogContent = new StackPanel
        {
            Spacing = 15
        };
        
        // Title
        var title = new TextBlock
        {
            Text = "Create New Project",
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 10)
        };
        dialogContent.Children.Add(title);
        
        // Project name label
        var nameLabel = new TextBlock
        {
            Text = "Project Name:",
            FontSize = 13,
            Foreground = Brushes.White
        };
        dialogContent.Children.Add(nameLabel);
        
        // Project name input
        var projectNameInput = new DosiTextBox
        {
            Width = 350,
            Height = 32,
            Placeholder = "Enter project name..."
        };
        dialogContent.Children.Add(projectNameInput);
        
        // Buttons panel
        var buttonsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10,
            Margin = new Thickness(0, 15, 0, 0)
        };
        
        // Cancel button
        var cancelButton = new Button
        {
            Content = "Cancel",
            Background = new SolidColorBrush(Color.FromRgb(60, 60, 65)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(20, 8),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        cancelButton.PointerEntered += (_, _) => cancelButton.Background = new SolidColorBrush(Color.FromRgb(80, 80, 85));
        cancelButton.PointerExited += (_, _) => cancelButton.Background = new SolidColorBrush(Color.FromRgb(60, 60, 65));
        
        // Create button
        var createButton = new Button
        {
            Content = "Create",
            Background = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(20, 8),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        
        var normalBg = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Primary);
        var hoverBg = new SolidColorBrush(AccentManager.Instance.CurrentTheme.Light);
        createButton.PointerEntered += (_, _) => createButton.Background = hoverBg;
        createButton.PointerExited += (_, _) => createButton.Background = normalBg;
        
        buttonsPanel.Children.Add(cancelButton);
        buttonsPanel.Children.Add(createButton);
        dialogContent.Children.Add(buttonsPanel);
        
        dialog.Child = dialogContent;
        overlay.Child = dialog;
        
        // Add to editor panel
        _editorPanel?.Children.Add(overlay);
        
        // Focus the text input
        projectNameInput.Focus();
        
        // Cancel button action
        cancelButton.Click += (_, _) =>
        {
            _editorPanel?.Children.Remove(overlay);
            // Show welcome screen if no project is loaded
            if (_currentProject == null)
            {
                ShowWelcomeScreen();
            }
        };
        
        // Create button action
        createButton.Click += (_, _) =>
        {
            var projectName = projectNameInput.Text?.Trim();
            
            if (string.IsNullOrWhiteSpace(projectName))
            {
                WriteOutput("Please enter a project name", true);
                return;
            }
            
            // Validate project name (no special characters that could cause path issues)
            var invalidChars = Path.GetInvalidFileNameChars();
            if (projectName.Any(c => invalidChars.Contains(c)))
            {
                WriteOutput("Project name contains invalid characters", true);
                return;
            }
            
            // Check if project already exists
            var projectPath = Path.Combine(_ideProjectsPath, projectName);
            if (Directory.Exists(projectPath))
            {
                WriteOutput($"A project named '{projectName}' already exists", true);
                return;
            }
            
            // Remove dialog and create project
            _editorPanel?.Children.Remove(overlay);
            CreateProjectWithName(projectName);
        };
        
        // Also handle Enter key to create
        projectNameInput.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                createButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            }
            else if (e.Key == Key.Escape)
            {
                cancelButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            }
        };
    }
    
    private void CreateProjectWithName(string projectName)
    {
        var projectPath = Path.Combine(_ideProjectsPath, projectName);
        
        try
        {
            // Create project directory
            Directory.CreateDirectory(projectPath);
            
            // Create project file
            _currentProject = new DosiProject
            {
                Name = projectName,
                Version = "1.0.0",
                Author = UserManager.Instance.CurrentUser?.Username ?? "DOSI User",
                MainFile = "Program.cs"
            };
            
            var projectFilePath = Path.Combine(projectPath, "project.json");
            var json = JsonSerializer.Serialize(_currentProject, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(projectFilePath, json);
            
            // Create main program file with template
            var mainFilePath = Path.Combine(projectPath, "Program.cs");
            File.WriteAllText(mainFilePath, GetNewProjectTemplate(projectName));
            
            _currentProjectPath = projectPath;
            _currentFilePath = mainFilePath;
            _hasUnsavedChanges = false;
            
            // Update UI
            RefreshProjectExplorer();
            LoadFile(mainFilePath);
            
            WriteOutput($"Created new project: {projectName}");
            UpdateWindowTitle();
        }
        catch (Exception ex)
        {
            WriteOutput($"Error creating project: {ex.Message}", true);
        }
    }
    
    private async void OpenProject()
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null) return;
            
            var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new Avalonia.Platform.Storage.FolderPickerOpenOptions
            {
                Title = "Open DOSI Project",
                AllowMultiple = false
            });
            
            if (folders.Count == 0) return;
            
            var projectPath = folders[0].Path.LocalPath;
            var projectFilePath = Path.Combine(projectPath, "project.json");
            
            if (!File.Exists(projectFilePath))
            {
                WriteOutput("No project.json found in selected folder", true);
                return;
            }
            
            var json = await File.ReadAllTextAsync(projectFilePath);
            _currentProject = JsonSerializer.Deserialize<DosiProject>(json);
            _currentProjectPath = projectPath;
            
            RefreshProjectExplorer();
            
            // Load main file if exists
            if (_currentProject?.MainFile != null)
            {
                var mainFilePath = Path.Combine(projectPath, _currentProject.MainFile);
                if (File.Exists(mainFilePath))
                {
                    LoadFile(mainFilePath);
                }
            }
            
            WriteOutput($"Opened project: {_currentProject?.Name}");
            UpdateWindowTitle();
        }
        catch (Exception ex)
        {
            WriteOutput($"Error opening project: {ex.Message}", true);
        }
    }
    
    private void SaveProject()
    {
        if (_currentFilePath == null || _codeEditor == null) return;
        
        try
        {
            File.WriteAllText(_currentFilePath, _codeEditor.Text);
            _hasUnsavedChanges = false;
            UpdateWindowTitle();
            WriteOutput($"Saved: {Path.GetFileName(_currentFilePath)}");
        }
        catch (Exception ex)
        {
            WriteOutput($"Error saving file: {ex.Message}", true);
        }
    }
    
    private void AddNewFile()
    {
        if (_currentProjectPath == null) return;
        
        var fileName = $"NewFile_{DateTime.Now:HHmmss}.cs";
        var filePath = Path.Combine(_currentProjectPath, fileName);
        
        try
        {
            File.WriteAllText(filePath, GetNewFileTemplate(fileName));
            RefreshProjectExplorer();
            LoadFile(filePath);
            WriteOutput($"Created new file: {fileName}");
        }
        catch (Exception ex)
        {
            WriteOutput($"Error creating file: {ex.Message}", true);
        }
    }
    
    private void RefreshProjectExplorer()
    {
        if (_projectExplorer == null || _currentProjectPath == null) return;
        
        _projectExplorer.ClearItems();
        
        try
        {
            var files = Directory.GetFiles(_currentProjectPath, "*.cs");
            foreach (var file in files)
            {
                _projectExplorer.AddItem(Path.GetFileName(file));
            }
            
            // Add project.json if exists
            var projectFile = Path.Combine(_currentProjectPath, "project.json");
            if (File.Exists(projectFile))
            {
                _projectExplorer.AddItem("project.json");
            }
        }
        catch (Exception ex)
        {
            WriteOutput($"Error refreshing project explorer: {ex.Message}", true);
        }
    }
    
    #endregion
    
    #region Build and Run
    
    private async void BuildProject()
    {
        if (_currentProjectPath == null || _currentProject == null)
        {
            WriteOutput("No project loaded", true);
            return;
        }
        
        // Save current file first to ensure all changes are on disk
        SaveProject();
        
        ClearOutput();
        WriteOutput("Starting build...");
        
        try
        {
            // Create/update the .csproj file
            var csprojPath = Path.Combine(_currentProjectPath, $"{_currentProject.Name}.csproj");
            var csprojContent = GetCsprojTemplate(_currentProject.Name);
            await File.WriteAllTextAsync(csprojPath, csprojContent);
            
            // Clean first to ensure fresh build
            WriteOutput("Cleaning...");
            var cleanStartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"clean \"{csprojPath}\" -c Release",
                WorkingDirectory = _currentProjectPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            
            using (var cleanProcess = Process.Start(cleanStartInfo))
            {
                if (cleanProcess != null)
                {
                    await cleanProcess.WaitForExitAsync();
                }
            }
            
            // Run dotnet build with --no-incremental to force full rebuild
            WriteOutput("Compiling...");
            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"build \"{csprojPath}\" -c Release --no-incremental",
                WorkingDirectory = _currentProjectPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            
            using var process = Process.Start(startInfo);
            if (process == null)
            {
                WriteOutput("Failed to start build process", true);
                return;
            }
            
            var output = await process.StandardOutput.ReadToEndAsync();
            var error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            
            if (!string.IsNullOrEmpty(output))
            {
                foreach (var line in output.Split('\n'))
                {
                    if (!string.IsNullOrWhiteSpace(line))
                        WriteOutput(line.Trim());
                }
            }
            
            if (!string.IsNullOrEmpty(error))
            {
                foreach (var line in error.Split('\n'))
                {
                    if (!string.IsNullOrWhiteSpace(line))
                        WriteOutput(line.Trim(), line.Contains("error", StringComparison.OrdinalIgnoreCase));
                }
            }
            
            if (process.ExitCode == 0)
            {
                WriteOutput("Build succeeded!");
            }
            else
            {
                WriteOutput("Build failed!", true);
            }
        }
        catch (Exception ex)
        {
            WriteOutput($"Build error: {ex.Message}", true);
        }
    }
    
    private async void RunProject()
    {
        if (_currentProjectPath == null || _currentProject == null)
        {
            WriteOutput("No project loaded", true);
            return;
        }
        
        // Save first to ensure all changes are written to disk
        SaveProject();
        ClearOutput();
        WriteOutput("Building before run...");
        
        try
        {
            var csprojPath = Path.Combine(_currentProjectPath, $"{_currentProject.Name}.csproj");
            
            // Ensure csproj exists
            if (!File.Exists(csprojPath))
            {
                var csprojContent = GetCsprojTemplate(_currentProject.Name);
                await File.WriteAllTextAsync(csprojPath, csprojContent);
            }
            
            // Clean the project first to ensure fresh build
            var cleanStartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"clean \"{csprojPath}\" -c Release",
                WorkingDirectory = _currentProjectPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            
            using var cleanProcess = Process.Start(cleanStartInfo);
            if (cleanProcess != null)
            {
                await cleanProcess.WaitForExitAsync();
            }
            
            // Build the project with --no-incremental to force full rebuild
            var buildStartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"build \"{csprojPath}\" -c Release --no-incremental",
                WorkingDirectory = _currentProjectPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            
            using var buildProcess = Process.Start(buildStartInfo);
            if (buildProcess == null)
            {
                WriteOutput("Failed to start build process", true);
                return;
            }
            
            _ = await buildProcess.StandardOutput.ReadToEndAsync();
            var buildError = await buildProcess.StandardError.ReadToEndAsync();
            await buildProcess.WaitForExitAsync();
            
            if (buildProcess.ExitCode != 0)
            {
                WriteOutput("Build failed! Cannot run.", true);
                if (!string.IsNullOrEmpty(buildError))
                {
                    foreach (var line in buildError.Split('\n'))
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                            WriteOutput(line.Trim(), true);
                    }
                }
                return;
            }
            
            WriteOutput("Build succeeded. Loading application...");
            
            // Find the compiled DLL
            var dllPath = Path.Combine(_currentProjectPath, "bin", "Release", "net9.0", $"{_currentProject.Name}.dll");
            
            if (!File.Exists(dllPath))
            {
                WriteOutput($"Compiled DLL not found at: {dllPath}", true);
                return;
            }
            
            // Copy DLL to a unique temp location to avoid file locking and caching
            var tempDir = Path.Combine(Path.GetTempPath(), "DOSI_IDE", Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            var tempDllPath = Path.Combine(tempDir, $"{_currentProject.Name}.dll");
            File.Copy(dllPath, tempDllPath, overwrite: true);
            
            // Also copy any dependencies (other DLLs in the output folder)
            var outputDir = Path.GetDirectoryName(dllPath)!;
            foreach (var file in Directory.GetFiles(outputDir, "*.dll"))
            {
                var fileName = Path.GetFileName(file);
                if (fileName != $"{_currentProject.Name}.dll")
                {
                    var destFile = Path.Combine(tempDir, fileName);
                    if (!File.Exists(destFile))
                    {
                        try { File.Copy(file, destFile); } catch { /* ignore */ }
                    }
                }
            }
            
            // Load the assembly using SharedDependencyLoadContext to share types with main app
            var loadContext = new DOSI.Core.Applications.SharedDependencyLoadContext(
                $"DosiApp_{Guid.NewGuid()}", 
                tempDir
            );
            
            var assembly = loadContext.LoadFromAssemblyPath(tempDllPath);
            
            // Find types that inherit from DosiApplicationBase
            Type? appType = null;
            foreach (var type in assembly.GetTypes())
            {
                if (type.BaseType?.Name == "DosiApplicationBase" || 
                    type.GetInterfaces().Any(i => i.Name == "IDosiApplication"))
                {
                    appType = type;
                    break;
                }
            }
            
            if (appType == null)
            {
                WriteOutput("No DOSI application class found in assembly", true);
                WriteOutput("Make sure your class inherits from DosiApplicationBase", true);
                return;
            }
            
            WriteOutput($"Found application: {appType.Name}");
            
            // Create instance of the application
            var appInstance = Activator.CreateInstance(appType);
            if (appInstance == null)
            {
                WriteOutput("Failed to create application instance", true);
                return;
            }
            
            // Cast to IDosiApplication and launch via ApplicationManager
            if (appInstance is DOSI.Core.Applications.IDosiApplication dosiApp)
            {
                // Unregister any previous run of this app
                if (DOSI.Core.Applications.ApplicationManager.Instance.IsApplicationRegistered(dosiApp.AppId))
                {
                    DOSI.Core.Applications.ApplicationManager.Instance.UnregisterApplication(dosiApp.AppId);
                }
                
                // Register temporarily for this run
                DOSI.Core.Applications.ApplicationManager.Instance.RegisterApplication(dosiApp);
                
                // Launch the application through ApplicationManager
                var runningInstance = DOSI.Core.Applications.ApplicationManager.Instance.LaunchApplication(dosiApp);
                
                if (runningInstance != null)
                {
                    // Position the window near the IDE
                    var ideLeft = Canvas.GetLeft(this);
                    var ideTop = Canvas.GetTop(this);
                    Canvas.SetLeft(runningInstance.MainWindow, ideLeft + 50);
                    Canvas.SetTop(runningInstance.MainWindow, ideTop + 50);
                    
                    WriteOutput($"Application '{dosiApp.Name}' is now running!");
                }
                else
                {
                    WriteOutput("Failed to launch application", true);
                }
            }
            else
            {
                WriteOutput("Application does not implement IDosiApplication interface", true);
                WriteOutput("Make sure your class inherits from DosiApplicationBase", true);
            }
        }
        catch (Exception ex)
        {
            WriteOutput($"Run error: {ex.Message}", true);
            if (ex.InnerException != null)
            {
                WriteOutput($"Inner error: {ex.InnerException.Message}", true);
            }
        }
    }
    
    private Canvas? FindCanvas(Control parent)
    {
        if (parent is Canvas canvas)
            return canvas;
        
        if (parent is Panel panel)
        {
            foreach (var child in panel.Children.OfType<Control>())
            {
                var found = FindCanvas(child);
                if (found != null)
                    return found;
            }
        }
        
        if (parent is ContentControl contentControl && contentControl.Content is Control content)
        {
            return FindCanvas(content);
        }
        
        return null;
    }
    
    private async void PublishProject()
    {
        if (_currentProjectPath == null || _currentProject == null)
        {
            WriteOutput("No project loaded", true);
            return;
        }
        
        // Save first to ensure all changes are written to disk
        SaveProject();
        ClearOutput();
        WriteOutput("Publishing application...");
        
        try
        {
            var csprojPath = Path.Combine(_currentProjectPath, $"{_currentProject.Name}.csproj");
            
            // Ensure csproj exists or update it
            var csprojContent = GetCsprojTemplate(_currentProject.Name);
            await File.WriteAllTextAsync(csprojPath, csprojContent);
            
            // Clean the project first to ensure fresh build
            WriteOutput("Cleaning project...");
            var cleanStartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"clean \"{csprojPath}\" -c Release",
                WorkingDirectory = _currentProjectPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            
            using (var cleanProcess = Process.Start(cleanStartInfo))
            {
                if (cleanProcess != null)
                {
                    await cleanProcess.WaitForExitAsync();
                }
            }
            
            // Build the project with --no-incremental to force full rebuild
            WriteOutput("Building project...");
            var buildStartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"build \"{csprojPath}\" -c Release --no-incremental",
                WorkingDirectory = _currentProjectPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            
            using var buildProcess = Process.Start(buildStartInfo);
            if (buildProcess == null)
            {
                WriteOutput("Failed to start build process", true);
                return;
            }
            
            var buildOutput = await buildProcess.StandardOutput.ReadToEndAsync();
            var buildError = await buildProcess.StandardError.ReadToEndAsync();
            await buildProcess.WaitForExitAsync();
            
            if (buildProcess.ExitCode != 0)
            {
                WriteOutput("Build failed! Cannot publish.", true);
                if (!string.IsNullOrEmpty(buildError))
                {
                    foreach (var line in buildError.Split('\n'))
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                            WriteOutput(line.Trim(), true);
                    }
                }
                return;
            }
            
            WriteOutput("Build succeeded.");
            
            // Get user's Applications folder
            var currentUser = UserManager.Instance.CurrentUser;
            if (currentUser == null)
            {
                WriteOutput("No user logged in. Cannot publish.", true);
                return;
            }
            
            var userAppsPath = Path.Combine(
                SystemConfiguration.DosiRootPath, 
                "Users", 
                currentUser.Username, 
                "Applications"
            );
            
            // Create Applications folder if it doesn't exist
            if (!Directory.Exists(userAppsPath))
            {
                Directory.CreateDirectory(userAppsPath);
            }
            
            // Create app-specific folder
            var appFolderPath = Path.Combine(userAppsPath, _currentProject.Name);
            if (Directory.Exists(appFolderPath))
            {
                // Remove existing version
                Directory.Delete(appFolderPath, recursive: true);
            }
            Directory.CreateDirectory(appFolderPath);
            
            // Copy the compiled DLL and dependencies
            var buildOutputPath = Path.Combine(_currentProjectPath, "bin", "Release", "net9.0");
            if (!Directory.Exists(buildOutputPath))
            {
                WriteOutput($"Build output not found at: {buildOutputPath}", true);
                return;
            }
            
            WriteOutput("Copying files...");
            
            // Copy all DLLs except system ones
            var filesToCopy = Directory.GetFiles(buildOutputPath, "*.dll")
                .Where(f => !IsSystemAssembly(Path.GetFileName(f)))
                .ToList();
            
            foreach (var file in filesToCopy)
            {
                var destPath = Path.Combine(appFolderPath, Path.GetFileName(file));
                File.Copy(file, destPath, overwrite: true);
            }
            
            // Create app manifest file
            var manifest = new PublishedAppManifest
            {
                Name = _currentProject.Name,
                Version = _currentProject.Version,
                Author = _currentProject.Author,
                Description = _currentProject.Description ?? "A DOSI application",
                MainAssembly = $"{_currentProject.Name}.dll",
                PublishedDate = DateTime.Now,
                AppId = $"com.dosi.{_currentProject.Name.ToLower()}"
            };
            
            var manifestPath = Path.Combine(appFolderPath, "manifest.json");
            var manifestJson = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(manifestPath, manifestJson);
            
            WriteOutput($"Application published to: {appFolderPath}");
            
            // Try to register the application with ApplicationManager
            WriteOutput("Registering application...");
            
            var dllPath = Path.Combine(appFolderPath, $"{_currentProject.Name}.dll");
            if (File.Exists(dllPath))
            {
                try
                {
                    // First, unregister any existing version of this app
                    var appId = $"com.dosi.{_currentProject.Name.ToLower()}";
                    if (DOSI.Core.Applications.ApplicationManager.Instance.IsApplicationRegistered(appId))
                    {
                        DOSI.Core.Applications.ApplicationManager.Instance.UnregisterApplication(appId);
                        WriteOutput("Unregistered previous version.");
                    }
                    
                    // Load the assembly using a shared context that resolves DOSI.Core from the main app
                    var loadContext = new DOSI.Core.Applications.SharedDependencyLoadContext(
                        $"PublishedApp_{_currentProject.Name}_{Guid.NewGuid()}", 
                        appFolderPath
                    );
                    
                    // Load from bytes to avoid file locking and caching issues
                    var assembly = loadContext.LoadFromAssemblyPathFresh(dllPath);
                    
                    // Find the application type
                    Type? appType = null;
                    foreach (var type in assembly.GetTypes())
                    {
                        if (type.BaseType?.Name == "DosiApplicationBase" || 
                            type.GetInterfaces().Any(i => i.Name == "IDosiApplication"))
                        {
                            appType = type;
                            break;
                        }
                    }
                    
                    if (appType != null)
                    {
                        var appInstance = Activator.CreateInstance(appType);
                        if (appInstance is DOSI.Core.Applications.IDosiApplication dosiApp)
                        {
                            // Register the application (we already unregistered any previous version above)
                            DOSI.Core.Applications.ApplicationManager.Instance.RegisterApplication(dosiApp);
                            WriteOutput($"Application '{dosiApp.Name}' registered successfully!");
                            WriteOutput("It will now appear in the Applications Menu.");
                        }
                    }
                    else
                    {
                        WriteOutput("Warning: Could not find application class for registration", true);
                        WriteOutput("The app is published but won't appear in the menu until next restart.");
                    }
                }
                catch (Exception ex)
                {
                    WriteOutput($"Warning: Could not register application: {ex.Message}", true);
                    WriteOutput("The app is published and will be available after restart.");
                }
            }
            
            WriteOutput("");
            WriteOutput("=== PUBLISH COMPLETE ===");
            WriteOutput($"Application: {_currentProject.Name}");
            WriteOutput($"Location: {appFolderPath}");
            WriteOutput("The application is now available in your Applications Menu.");
        }
        catch (Exception ex)
        {
            WriteOutput($"Publish error: {ex.Message}", true);
            if (ex.InnerException != null)
            {
                WriteOutput($"Inner error: {ex.InnerException.Message}", true);
            }
        }
    }
    
    private static bool IsSystemAssembly(string fileName)
    {
        // Skip copying system assemblies that are already available
        var systemPrefixes = new[]
        {
            "System.", "Microsoft.", "Avalonia.", "DOSI.Core.",
            "netstandard.", "mscorlib.", "WindowsBase."
        };
        
        return systemPrefixes.Any(prefix => 
            fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
    
    #endregion
    
    #region Templates
    
    private static string GetNewProjectTemplate(string projectName)
    {
        return $@"// {projectName} - A DOSI Application
// Created with DOSI IDE

using Avalonia.Controls;
using Avalonia.Media;
using DOSI.Core.Applications;
using DOSI.Core.Windowing;

namespace {projectName.Replace("-", "_").Replace(".", "_")};

public class {projectName.Replace("-", "_").Replace(".", "_")}App : DosiApplicationBase
{{
    public override string AppId => ""com.dosi.{projectName.ToLower()}"";
    public override string Name => ""{projectName}"";
    public override string Description => ""A custom DOSI application"";

    public override IDosiApplicationInstance CreateInstance()
    {{
        return new AppInstance(this);
    }}
}}

public class AppInstance : DosiApplicationInstanceBase
{{
    private readonly DosiWindow _window;

    public AppInstance(IDosiApplication app) : base(app)
    {{
        _window = new DosiWindow
        {{
            WindowTitle = ""{projectName}"",
            Width = 400,
            Height = 300,
            WindowContent = new TextBlock
            {{
                Text = ""Hello from {projectName}!"",
                FontSize = 18,
                Foreground = Brushes.Black,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            }}
        }};
    }}

    public override DosiWindow MainWindow => _window;
}}

// To publish this application and make it available in the Applications Menu:
// 1. Click 'Publish' in the IDE menu (or press Ctrl+P)
// 2. The application will be compiled and installed to your Applications folder
// 3. It will automatically appear in the Applications Menu
";
    }
    
    private static string GetNewFileTemplate(string fileName)
    {
        var className = Path.GetFileNameWithoutExtension(fileName).Replace("-", "_").Replace(".", "_");
        return $@"// {fileName}
// Created with DOSI IDE

namespace MyDosiApp;

public class {className}
{{
    public {className}()
    {{
        // Constructor
    }}
    
    public void DoSomething()
    {{
        // Your code here
    }}
}}
";
    }
    
    private static string GetCsprojTemplate(string projectName)
    {
        // Get the path to DOSI.Core.dll from the running application's directory
        var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
        var dosiCorePath = Path.Combine(appDirectory, "DOSI.Core.dll");
        
        // Use forward slashes for cross-platform compatibility in MSBuild
        var normalizedPath = dosiCorePath.Replace("\\", "/");
        
        return $@"<Project Sdk=""Microsoft.NET.Sdk"">

  <PropertyGroup>
    <OutputType>Library</OutputType>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <AssemblyName>{projectName}</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include=""Avalonia"" Version=""11.3.9"" />
  </ItemGroup>

  <!-- Reference DOSI.Core from the application directory -->
  <ItemGroup>
    <Reference Include=""DOSI.Core"">
      <HintPath>{normalizedPath}</HintPath>
    </Reference>
  </ItemGroup>

</Project>
";
    }
    
    #endregion
    
    #region Keyboard Shortcuts
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            switch (e.Key)
            {
                case Key.N:
                    NewProject();
                    e.Handled = true;
                    break;
                case Key.O:
                    OpenProject();
                    e.Handled = true;
                    break;
                case Key.S:
                    SaveProject();
                    e.Handled = true;
                    break;
                case Key.P:
                    PublishProject();
                    e.Handled = true;
                    break;
            }
        }
        else
        {
            switch (e.Key)
            {
                case Key.F5:
                    RunProject();
                    e.Handled = true;
                    break;
                case Key.F6:
                    BuildProject();
                    e.Handled = true;
                    break;
            }
        }
    }
    
    #endregion
}

/// <summary>
/// Represents a DOSI IDE project.
/// </summary>
public class DosiProject
{
    public string Name { get; set; } = "Untitled";
    public string Version { get; set; } = "1.0.0";
    public string Author { get; set; } = "Unknown";
    public string? MainFile { get; set; }
    public string? Description { get; set; }
    public List<string> Files { get; set; } = new();
    public List<string> References { get; set; } = new();
}

/// <summary>
/// Manifest file for a published DOSI application.
/// </summary>
public class PublishedAppManifest
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0.0";
    public string Author { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string MainAssembly { get; set; } = string.Empty;
    public string AppId { get; set; } = string.Empty;
    public DateTime PublishedDate { get; set; } = DateTime.Now;
}

