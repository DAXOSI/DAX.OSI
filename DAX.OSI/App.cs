using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using DOSI.Core.System;
using DOSI.Core.Accent;
using DOSI.Core.Users;

namespace DAX.OSI;

public class App : Application
{
    public override void Initialize()
    {
        // Verify and create DOSI root folder at startup
        SystemConfiguration.CreateDosiRootFolder();
        
        // Load system settings (creates default if not exists)
        var settings = SystemConfiguration.LoadSettings();
        
        // Save settings to ensure SystemSettings.json exists in DOSI folder
        SystemConfiguration.SaveSettings(settings);
        
        // Apply default accent theme from settings
        AccentManager.Instance.SetTheme(settings.DefaultAccent);
        
        // Verify at least one user profile exists, create default if not
        EnsureDefaultUserExists();
    }

    private static void EnsureDefaultUserExists()
    {
        var userManager = UserManager.Instance;
        
        // If no users exist, create a default user
        if (userManager.Users.Count == 0)
        {
            userManager.CreateUser("DefaultUser", isAdmin: true);
        }
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}