using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using DOSI.Core.Accent;
using DOSI.Core.Controls;
using DOSI.Core.Users;
using DOSI.Core.Windowing;

namespace DAX.OSI.UI;

public class LoginScreen : DosiScreen
{
    private WrapPanel? _userIconsPanel;
    private StackPanel? _loginContainer;
    
    // Selected user UI elements
    private Panel? _selectedUserPanel;
    private DosiUserProfileIcon? _selectedProfileIcon;
    private DosiTextBox? _passwordTextBox;
    private TextBlock? _notYouText;
    private bool _isUserSelected;
    private User? _selectedUser;
    
    // Track if login screen is ready for interaction
    private bool _isReady;
    private readonly List<DosiUserProfileIcon> _profileIcons = new();
    
    // Event for successful login
    public event EventHandler<User>? LoginSuccessful;

    public LoginScreen()
    {
        Type = ScreenType.Login;
        ScreenName = "Login Screen";

        BuildContent();
        
        // Subscribe to accent changes to update background with crossfade
        AccentManager.Instance.ThemeChanged += OnAccentThemeChanged;
        
        // Unsubscribe when detached
        DetachedFromVisualTree += (_, _) =>
        {
            AccentManager.Instance.ThemeChanged -= OnAccentThemeChanged;
        };
    }
    
    private async void OnAccentThemeChanged(object? sender, AccentChangedEventArgs e)
    {
        // Only transition if no user is logged in (we're still at login screen)
        if (UserManager.Instance.CurrentUser == null)
        {
            await TransitionToAccentAsync(e.Theme, 400);
        }
    }

    private void BuildContent()
    {
        // Create a centered container for login UI
        _loginContainer = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 30
        };

        // User icons container
        _userIconsPanel = new WrapPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Orientation = Orientation.Horizontal
        };

        // Load user profiles and create icons
        LoadUserProfiles();
        
        _loginContainer.Children.Add(_userIconsPanel);

        // Create selected user panel (initially hidden)
        BuildSelectedUserPanel();

        ContentPanel?.Children.Add(_loginContainer);
        if (_selectedUserPanel != null)
        {
            ContentPanel?.Children.Add(_selectedUserPanel);
        }
    }

    private void BuildSelectedUserPanel()
    {
        _selectedUserPanel = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Opacity = 0,
            IsVisible = false
        };

        var container = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 20
        };

        // Selected profile icon (will be configured when user is selected)
        _selectedProfileIcon = new DosiUserProfileIcon
        {
            Size = 150,
            ShowUsernameLabel = true,
            IsInteractive = false,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        // Password text box
        _passwordTextBox = new DosiTextBox
        {
            Width = 250,
            Placeholder = "Enter password...",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        
        // Handle Enter key for password submission
        _passwordTextBox.KeyDown += OnPasswordKeyDown;

        // "Not you?" text
        _notYouText = new TextBlock
        {
            Text = "Not you?",
            FontSize = 14,
            Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        // Handle "Not you?" click
        _notYouText.PointerPressed += async (_, _) =>
        {
            await ShowUserSelectionAsync();
        };

        // Hover effects for "Not you?"
        _notYouText.PointerEntered += (_, _) =>
        {
            _notYouText.Foreground = Brushes.White;
        };
        _notYouText.PointerExited += (_, _) =>
        {
            _notYouText.Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255));
        };

        container.Children.Add(_selectedProfileIcon);
        container.Children.Add(_passwordTextBox);
        container.Children.Add(_notYouText);

        _selectedUserPanel.Children.Add(container);
    }

    private void LoadUserProfiles()
    {
        if (_userIconsPanel == null)
            return;

        _userIconsPanel.Children.Clear();
        _profileIcons.Clear();

        var users = UserManager.Instance.Users;

        foreach (var user in users)
        {
            // Create profile icon with username label
            var profileIcon = new DosiUserProfileIcon
            {
                Size = 120,
                ShowUsernameLabel = true,
                Margin = new Avalonia.Thickness(15, 0),
                IsInteractive = false, // Disabled until transition completes
                IsHitTestVisible = false // Not clickable until ready
            };
            profileIcon.SetFromUser(user);

            // Handle click to login
            profileIcon.Clicked += (_, _) =>
            {
                if (_isReady)
                {
                    OnUserSelected(user);
                }
            };

            _profileIcons.Add(profileIcon);
            _userIconsPanel.Children.Add(profileIcon);
        }
    }
    
    /// <summary>
    /// Enables user profile icons for interaction. Call after boot transition completes.
    /// </summary>
    public void EnableInteraction()
    {
        _isReady = true;
        foreach (var icon in _profileIcons)
        {
            icon.IsInteractive = true;
            icon.IsHitTestVisible = true;
        }
    }

    private async void OnUserSelected(User user)
    {
        if (_isUserSelected) return;
        _isUserSelected = true;
        _selectedUser = user;

        // Configure the selected profile icon
        _selectedProfileIcon?.SetFromUser(user);

        // Set the global accent theme to match the user's accent color
        var userTheme = DOSI.Core.Accent.AccentManager.Instance.GetTheme(user.ProfileAccent);
        if (userTheme != null)
        {
            // Set the global theme - this will update all controls listening to ThemeChanged
            DOSI.Core.Accent.AccentManager.Instance.SetTheme(user.ProfileAccent);
            
            // Start background transition (don't await - let it run in parallel with other animations)
            _ = TransitionToAccentAsync(userTheme, 600);
        }
        else if (Color.TryParse(user.ProfileAccent, out var color))
        {
            // Fall back to color-based transition
            _ = TransitionToColorAsync(color, 600);
        }

        // Get the clicked icon to fade it out last
        DosiUserProfileIcon? clickedIcon = null;
        var otherIcons = new List<DosiUserProfileIcon>();
        
        if (_userIconsPanel != null)
        {
            foreach (var child in _userIconsPanel.Children)
            {
                if (child is DosiUserProfileIcon icon)
                {
                    if (icon.Username == user.Username)
                    {
                        clickedIcon = icon;
                    }
                    else
                    {
                        otherIcons.Add(icon);
                    }
                }
            }
        }

        // Fade out other icons first
        var fadeOutTasks = new List<Task>();
        foreach (var icon in otherIcons)
        {
            icon.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(200),
                    Easing = new CubicEaseOut()
                }
            };
            icon.Opacity = 0;
            fadeOutTasks.Add(Task.Delay(200));
        }

        await Task.WhenAll(fadeOutTasks);
        await Task.Delay(100);

        // Fade out the clicked icon
        if (clickedIcon != null)
        {
            clickedIcon.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(250),
                    Easing = new CubicEaseOut()
                }
            };
            clickedIcon.Opacity = 0;
            await Task.Delay(250);
        }

        // Hide the login container
        if (_loginContainer != null)
        {
            _loginContainer.IsVisible = false;
        }

        // Show and fade in the selected user panel
        if (_selectedUserPanel != null)
        {
            _selectedUserPanel.IsVisible = true;
            _selectedUserPanel.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(300),
                    Easing = new CubicEaseOut()
                }
            };
            _selectedUserPanel.Opacity = 1;
            await Task.Delay(300);
        }

        // Focus the password text box
        _passwordTextBox?.Focus();
    }

    private async Task ShowUserSelectionAsync()
    {
        // Revert the global accent theme to the default
        var settings = DOSI.Core.System.SystemConfiguration.LoadSettings();
        var defaultTheme = DOSI.Core.Accent.AccentManager.Instance.GetTheme(settings.DefaultAccent);
        if (defaultTheme != null)
        {
            // Set the global theme back to default - this will update all controls
            DOSI.Core.Accent.AccentManager.Instance.SetTheme(settings.DefaultAccent);
            
            // Start background transition (don't await - let it run in parallel with other animations)
            _ = TransitionToAccentAsync(defaultTheme, 600);
        }

        // Fade out selected user panel
        if (_selectedUserPanel != null)
        {
            _selectedUserPanel.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(250),
                    Easing = new CubicEaseOut()
                }
            };
            _selectedUserPanel.Opacity = 0;
            await Task.Delay(250);
            _selectedUserPanel.IsVisible = false;
        }

        // Reset all icons and show login container
        if (_userIconsPanel != null)
        {
            foreach (var child in _userIconsPanel.Children)
            {
                if (child is DosiUserProfileIcon icon)
                {
                    icon.Opacity = 1;
                    icon.Transitions = null;
                }
            }
        }

        // Show and fade in login container
        if (_loginContainer != null)
        {
            _loginContainer.IsVisible = true;
            _loginContainer.Opacity = 0;
            _loginContainer.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(300),
                    Easing = new CubicEaseOut()
                }
            };
            _loginContainer.Opacity = 1;
            await Task.Delay(300);
        }

        _isUserSelected = false;
        _selectedUser = null;
        
        // Clear password field
        if (_passwordTextBox != null)
        {
            _passwordTextBox.Text = string.Empty;
        }
    }
    
    private async void OnPasswordKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await AttemptLogin();
            e.Handled = true;
        }
    }
    
    private async Task AttemptLogin()
    {
        if (_selectedUser == null || _passwordTextBox == null) return;
        
        var password = _passwordTextBox.Text ?? string.Empty;
        
        // Validate password
        if (_selectedUser.ValidatePassword(password))
        {
            // Login successful
            UserManager.Instance.Login(_selectedUser.Username, password);
            
            // Notify listeners
            LoginSuccessful?.Invoke(this, _selectedUser);
        }
        else
        {
            // Wrong password - shake the text box
            await ShakeTextBox();
            
            // Clear the password field
            _passwordTextBox.Text = string.Empty;
            _passwordTextBox.Focus();
        }
    }
    
    private async Task ShakeTextBox()
    {
        if (_passwordTextBox == null) return;
        
        // Get the original position
        var originalMargin = _passwordTextBox.Margin;
        var shakeDistance = 10;
        var shakeDuration = 50;
        
        // Shake sequence: right, left, right, left, center
        var positions = new[] { shakeDistance, -shakeDistance, shakeDistance, -shakeDistance, shakeDistance / 2, -shakeDistance / 2, 0 };
        
        foreach (var offset in positions)
        {
            _passwordTextBox.Margin = new Thickness(
                originalMargin.Left + offset, 
                originalMargin.Top, 
                originalMargin.Right - offset, 
                originalMargin.Bottom);
            await Task.Delay(shakeDuration);
        }
        
        // Restore original margin
        _passwordTextBox.Margin = originalMargin;
    }
}