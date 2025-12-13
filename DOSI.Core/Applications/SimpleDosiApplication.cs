using Avalonia.Media.Imaging;
using DOSI.Core.Windowing;

namespace DOSI.Core.Applications;

/// <summary>
/// A simple way to create DOSI applications using a factory pattern.
/// Use this for quick application creation without creating multiple classes.
/// </summary>
public class SimpleDosiApplication : DosiApplicationBase
{
    private readonly string _appId;
    private readonly string _name;
    private readonly Func<SimpleDosiApplication, DosiWindow> _windowFactory;
    
    public SimpleDosiApplication(
        string appId, 
        string name, 
        Func<SimpleDosiApplication, DosiWindow> windowFactory)
    {
        _appId = appId ?? throw new ArgumentNullException(nameof(appId));
        _name = name ?? throw new ArgumentNullException(nameof(name));
        _windowFactory = windowFactory ?? throw new ArgumentNullException(nameof(windowFactory));
    }
    
    public override string AppId => _appId;
    public override string Name => _name;
    
    private string _description = string.Empty;
    public override string Description => _description;
    public SimpleDosiApplication WithDescription(string description)
    {
        _description = description;
        return this;
    }
    
    private Version _version = new(1, 0, 0);
    public override Version Version => _version;
    public SimpleDosiApplication WithVersion(Version version)
    {
        _version = version;
        return this;
    }
    public SimpleDosiApplication WithVersion(int major, int minor, int build)
    {
        _version = new Version(major, minor, build);
        return this;
    }
    
    private string _author = "Unknown";
    public override string Author => _author;
    public SimpleDosiApplication WithAuthor(string author)
    {
        _author = author;
        return this;
    }
    
    private string _category = "Uncategorized";
    public override string Category => _category;
    public SimpleDosiApplication WithCategory(string category)
    {
        _category = category;
        return this;
    }
    
    private Bitmap? _icon;
    public override Bitmap? Icon => _icon;
    public SimpleDosiApplication WithIcon(Bitmap? icon)
    {
        _icon = icon;
        return this;
    }
    
    private bool _allowMultipleInstances = true;
    public override bool AllowMultipleInstances => _allowMultipleInstances;
    public SimpleDosiApplication WithMultipleInstances(bool allow)
    {
        _allowMultipleInstances = allow;
        return this;
    }
    
    public override IDosiApplicationInstance CreateInstance()
    {
        return new SimpleDosiApplicationInstance(this, _windowFactory(this));
    }
}

/// <summary>
/// Instance for SimpleDosiApplication.
/// </summary>
internal class SimpleDosiApplicationInstance : DosiApplicationInstanceBase
{
    private readonly DosiWindow _mainWindow;
    
    public SimpleDosiApplicationInstance(IDosiApplication application, DosiWindow mainWindow) 
        : base(application)
    {
        _mainWindow = mainWindow ?? throw new ArgumentNullException(nameof(mainWindow));
    }
    
    public override DosiWindow MainWindow => _mainWindow;
}
