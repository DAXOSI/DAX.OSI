using Avalonia.Media;

namespace DOSI.Core.Accent;

public class AccentTheme
{
    private string _name = string.Empty;
    private Color _primary;
    private Color _secondary;
    private Color _light;
    private Color _dark;
    private Color _foreground;

    /// <summary>
    /// Gets or sets the name of the accent theme.
    /// </summary>
    public string Name
    {
        get => _name;
        init => _name = value;
    }

    /// <summary>
    /// Gets or sets the primary accent color.
    /// </summary>
    public Color Primary
    {
        get => _primary;
        init => _primary = value;
    }

    /// <summary>
    /// Gets or sets the secondary accent color.
    /// </summary>
    public Color Secondary
    {
        get => _secondary;
        init => _secondary = value;
    }

    /// <summary>
    /// Gets or sets the accent color (lighter variant).
    /// </summary>
    public Color Light
    {
        get => _light;
        init => _light = value;
    }

    /// <summary>
    /// Gets or sets the accent color (darker variant).
    /// </summary>
    public Color Dark
    {
        get => _dark;
        init => _dark = value;
    }

    /// <summary>
    /// Gets or sets the text color for the accent.
    /// </summary>
    public Color Foreground
    {
        get => _foreground;
        init => _foreground = value;
    }
}

/// <summary>
/// Manages application accent colors and themes.
/// </summary>
public class AccentManager
{
    private static AccentManager? _instance;
    private AccentTheme _currentTheme;

    /// <summary>
    /// Gets the singleton instance of AccentManager.
    /// </summary>
    public static AccentManager Instance
    {
        get
        {
            _instance ??= new AccentManager();
            return _instance;
        }
    }

    /// <summary>
    /// Gets the current active accent theme.
    /// </summary>
    public AccentTheme CurrentTheme => _currentTheme;

    /// <summary>
    /// Event raised when the accent theme changes.
    /// </summary>
    public event EventHandler<AccentChangedEventArgs>? ThemeChanged;

    /// <summary>
    /// Predefined accent themes.
    /// </summary>
    private static readonly Dictionary<string, AccentTheme> PredefinedThemes = new()
    {
        // Blue theme
        {
            "Blue", new AccentTheme
            {
                Name = "Blue",
                Primary = Color.Parse("#2196F3"),
                Secondary = Color.Parse("#1976D2"),
                Light = Color.Parse("#64B5F6"),
                Dark = Color.Parse("#1565C0"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Purple theme
        {
            "Purple", new AccentTheme
            {
                Name = "Purple",
                Primary = Color.Parse("#9C27B0"),
                Secondary = Color.Parse("#7B1FA2"),
                Light = Color.Parse("#CE93D8"),
                Dark = Color.Parse("#6A1B9A"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },

        // Green theme
        {
            "Green", new AccentTheme
            {
                Name = "Green",
                Primary = Color.Parse("#4CAF50"),
                Secondary = Color.Parse("#388E3C"),
                Light = Color.Parse("#81C784"),
                Dark = Color.Parse("#2E7D32"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },

        // Red theme
        {
            "Red", new AccentTheme
            {
                Name = "Red",
                Primary = Color.Parse("#F44336"),
                Secondary = Color.Parse("#D32F2F"),
                Light = Color.Parse("#EF5350"),
                Dark = Color.Parse("#C62828"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },

        // Orange theme
        {
            "Orange", new AccentTheme
            {
                Name = "Orange",
                Primary = Color.Parse("#FF9800"),
                Secondary = Color.Parse("#F57C00"),
                Light = Color.Parse("#FFB74D"),
                Dark = Color.Parse("#E65100"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },

        // Cyan theme
        {
            "Cyan", new AccentTheme
            {
                Name = "Cyan",
                Primary = Color.Parse("#00BCD4"),
                Secondary = Color.Parse("#0097A7"),
                Light = Color.Parse("#4DD0E1"),
                Dark = Color.Parse("#00838F"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },

        // Pink theme
        {
            "Pink", new AccentTheme
            {
                Name = "Pink",
                Primary = Color.Parse("#E91E63"),
                Secondary = Color.Parse("#C2185B"),
                Light = Color.Parse("#F06292"),
                Dark = Color.Parse("#AD1457"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },

        // Indigo theme
        {
            "Indigo", new AccentTheme
            {
                Name = "Indigo",
                Primary = Color.Parse("#3F51B5"),
                Secondary = Color.Parse("#303F9F"),
                Light = Color.Parse("#7986CB"),
                Dark = Color.Parse("#283593"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },

        // Teal theme
        {
            "Teal", new AccentTheme
            {
                Name = "Teal",
                Primary = Color.Parse("#009688"),
                Secondary = Color.Parse("#00796B"),
                Light = Color.Parse("#4DB6AC"),
                Dark = Color.Parse("#004D40"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },

        // Lime theme
        {
            "Lime", new AccentTheme
            {
                Name = "Lime",
                Primary = Color.Parse("#CDDC39"),
                Secondary = Color.Parse("#AFB42B"),
                Light = Color.Parse("#E6EE9C"),
                Dark = Color.Parse("#827717"),
                Foreground = Color.Parse("#000000")
            }
        },
        
        // Rose Gold theme
        {
            "RoseGold", new AccentTheme
            {
                Name = "RoseGold",
                Primary = Color.Parse("#B76E79"),
                Secondary = Color.Parse("#9E5A65"),
                Light = Color.Parse("#D4A5A5"),
                Dark = Color.Parse("#8B4A52"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Coral theme
        {
            "Coral", new AccentTheme
            {
                Name = "Coral",
                Primary = Color.Parse("#FF7F50"),
                Secondary = Color.Parse("#E56B3E"),
                Light = Color.Parse("#FFA07A"),
                Dark = Color.Parse("#CD5B45"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Amber theme
        {
            "Amber", new AccentTheme
            {
                Name = "Amber",
                Primary = Color.Parse("#FFC107"),
                Secondary = Color.Parse("#FFA000"),
                Light = Color.Parse("#FFD54F"),
                Dark = Color.Parse("#FF8F00"),
                Foreground = Color.Parse("#000000")
            }
        },
        
        // Deep Purple theme
        {
            "DeepPurple", new AccentTheme
            {
                Name = "DeepPurple",
                Primary = Color.Parse("#673AB7"),
                Secondary = Color.Parse("#512DA8"),
                Light = Color.Parse("#9575CD"),
                Dark = Color.Parse("#4527A0"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Light Blue theme
        {
            "LightBlue", new AccentTheme
            {
                Name = "LightBlue",
                Primary = Color.Parse("#03A9F4"),
                Secondary = Color.Parse("#0288D1"),
                Light = Color.Parse("#4FC3F7"),
                Dark = Color.Parse("#0277BD"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Brown theme
        {
            "Brown", new AccentTheme
            {
                Name = "Brown",
                Primary = Color.Parse("#795548"),
                Secondary = Color.Parse("#5D4037"),
                Light = Color.Parse("#A1887F"),
                Dark = Color.Parse("#4E342E"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Blue Grey theme
        {
            "BlueGrey", new AccentTheme
            {
                Name = "BlueGrey",
                Primary = Color.Parse("#607D8B"),
                Secondary = Color.Parse("#455A64"),
                Light = Color.Parse("#90A4AE"),
                Dark = Color.Parse("#37474F"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Mint theme
        {
            "Mint", new AccentTheme
            {
                Name = "Mint",
                Primary = Color.Parse("#00C853"),
                Secondary = Color.Parse("#00A844"),
                Light = Color.Parse("#69F0AE"),
                Dark = Color.Parse("#008C3A"),
                Foreground = Color.Parse("#000000")
            }
        },
        
        // Lavender theme
        {
            "Lavender", new AccentTheme
            {
                Name = "Lavender",
                Primary = Color.Parse("#B39DDB"),
                Secondary = Color.Parse("#9575CD"),
                Light = Color.Parse("#D1C4E9"),
                Dark = Color.Parse("#7E57C2"),
                Foreground = Color.Parse("#000000")
            }
        },
        
        // Slate theme
        {
            "Slate", new AccentTheme
            {
                Name = "Slate",
                Primary = Color.Parse("#546E7A"),
                Secondary = Color.Parse("#455A64"),
                Light = Color.Parse("#78909C"),
                Dark = Color.Parse("#37474F"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Crimson theme
        {
            "Crimson", new AccentTheme
            {
                Name = "Crimson",
                Primary = Color.Parse("#DC143C"),
                Secondary = Color.Parse("#B91030"),
                Light = Color.Parse("#EF5350"),
                Dark = Color.Parse("#8B0A1A"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Gold theme
        {
            "Gold", new AccentTheme
            {
                Name = "Gold",
                Primary = Color.Parse("#FFD700"),
                Secondary = Color.Parse("#DAA520"),
                Light = Color.Parse("#FFE44D"),
                Dark = Color.Parse("#B8860B"),
                Foreground = Color.Parse("#000000")
            }
        },
        
        // Emerald theme
        {
            "Emerald", new AccentTheme
            {
                Name = "Emerald",
                Primary = Color.Parse("#50C878"),
                Secondary = Color.Parse("#3CB371"),
                Light = Color.Parse("#98FB98"),
                Dark = Color.Parse("#2E8B57"),
                Foreground = Color.Parse("#000000")
            }
        },
        
        // Sapphire theme
        {
            "Sapphire", new AccentTheme
            {
                Name = "Sapphire",
                Primary = Color.Parse("#0F52BA"),
                Secondary = Color.Parse("#0A3D8F"),
                Light = Color.Parse("#4169E1"),
                Dark = Color.Parse("#082567"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Magenta theme
        {
            "Magenta", new AccentTheme
            {
                Name = "Magenta",
                Primary = Color.Parse("#FF00FF"),
                Secondary = Color.Parse("#CC00CC"),
                Light = Color.Parse("#FF66FF"),
                Dark = Color.Parse("#990099"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Turquoise theme
        {
            "Turquoise", new AccentTheme
            {
                Name = "Turquoise",
                Primary = Color.Parse("#40E0D0"),
                Secondary = Color.Parse("#30C9B0"),
                Light = Color.Parse("#7FFFD4"),
                Dark = Color.Parse("#20B2AA"),
                Foreground = Color.Parse("#000000")
            }
        },
        
        // Plum theme
        {
            "Plum", new AccentTheme
            {
                Name = "Plum",
                Primary = Color.Parse("#8E4585"),
                Secondary = Color.Parse("#6B3A6B"),
                Light = Color.Parse("#DDA0DD"),
                Dark = Color.Parse("#4A2040"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Peach theme
        {
            "Peach", new AccentTheme
            {
                Name = "Peach",
                Primary = Color.Parse("#FFCBA4"),
                Secondary = Color.Parse("#E5A885"),
                Light = Color.Parse("#FFE5D0"),
                Dark = Color.Parse("#CC9970"),
                Foreground = Color.Parse("#000000")
            }
        },
        
        // Navy theme
        {
            "Navy", new AccentTheme
            {
                Name = "Navy",
                Primary = Color.Parse("#000080"),
                Secondary = Color.Parse("#000066"),
                Light = Color.Parse("#4169E1"),
                Dark = Color.Parse("#00004D"),
                Foreground = Color.Parse("#FFFFFF")
            }
        },
        
        // Sunset theme
        {
            "Sunset", new AccentTheme
            {
                Name = "Sunset",
                Primary = Color.Parse("#FF6B6B"),
                Secondary = Color.Parse("#EE5A5A"),
                Light = Color.Parse("#FF8E8E"),
                Dark = Color.Parse("#CC4545"),
                Foreground = Color.Parse("#FFFFFF")
            }
        }
    };

    private AccentManager()
    {
        // Initialize with Blue theme
        _currentTheme = PredefinedThemes["Blue"];
    }

    /// <summary>
    /// Sets the accent theme by name.
    /// </summary>
    public void SetTheme(string themeName)
    {
        if (PredefinedThemes.TryGetValue(themeName, out var theme))
        {
            _currentTheme = theme;
            OnThemeChanged(theme);
        }
    }

    /// <summary>
    /// Sets a custom accent theme.
    /// </summary>
    public void SetCustomTheme(AccentTheme theme)
    {
        _currentTheme = theme;
        OnThemeChanged(theme);
    }

    /// <summary>
    /// Gets a predefined theme by name.
    /// </summary>
    public AccentTheme? GetTheme(string themeName)
    {
        return PredefinedThemes.TryGetValue(themeName, out var theme) ? theme : null;
    }

    /// <summary>
    /// Gets all available theme names.
    /// </summary>
    public IEnumerable<string> GetAvailableThemes()
    {
        return PredefinedThemes.Keys;
    }

    /// <summary>
    /// Creates a custom theme with the specified colors.
    /// </summary>
    public AccentTheme CreateCustomTheme(string name, Color primary, Color secondary, Color light, Color dark, Color foreground)
    {
        return new AccentTheme
        {
            Name = name,
            Primary = primary,
            Secondary = secondary,
            Light = light,
            Dark = dark,
            Foreground = foreground
        };
    }

    /// <summary>
    /// Gets the primary accent color as a brush.
    /// </summary>
    public IBrush GetPrimaryBrush()
    {
        return new SolidColorBrush(_currentTheme.Primary);
    }

    /// <summary>
    /// Gets the secondary accent color as a brush.
    /// </summary>
    public IBrush GetSecondaryBrush()
    {
        return new SolidColorBrush(_currentTheme.Secondary);
    }

    /// <summary>
    /// Gets the light accent color as a brush.
    /// </summary>
    public IBrush GetLightBrush()
    {
        return new SolidColorBrush(_currentTheme.Light);
    }

    /// <summary>
    /// Gets the dark accent color as a brush.
    /// </summary>
    public IBrush GetDarkBrush()
    {
        return new SolidColorBrush(_currentTheme.Dark);
    }

    /// <summary>
    /// Gets the foreground accent color as a brush.
    /// </summary>
    public IBrush GetForegroundBrush()
    {
        return new SolidColorBrush(_currentTheme.Foreground);
    }

    protected virtual void OnThemeChanged(AccentTheme theme)
    {
        ThemeChanged?.Invoke(this, new AccentChangedEventArgs(theme));
    }
}

/// <summary>
/// Event arguments for theme change events.
/// </summary>
public class AccentChangedEventArgs : EventArgs
{
    private AccentTheme _theme;

    public AccentChangedEventArgs(AccentTheme theme)
    {
        _theme = theme;
    }

    /// <summary>
    /// Gets the new accent theme.
    /// </summary>
    public AccentTheme Theme
    {
        get => _theme;
        init => _theme = value;
    }
}