// filepath: /home/tyler/Desktop/DAX.OSI - Master Source/DOSI.Core/Applications/ApplicationManager.cs
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using Avalonia.Controls;
using DOSI.Core.Windowing;

namespace DOSI.Core.Applications;

/// <summary>
/// Manages all registered applications in the DOSI system.
/// Handles loading, unloading, and running applications.
/// </summary>
public class ApplicationManager
{
    private static ApplicationManager? _instance;
    private static readonly object Lock = new();
    
    private readonly Dictionary<string, IDosiApplication> _applications = new();
    private readonly Dictionary<Guid, IDosiApplicationInstance> _runningInstances = new();
    private readonly List<string> _applicationSearchPaths = new();
    
    private Canvas? _windowCanvas;
    
    public static ApplicationManager Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (Lock)
                {
                    _instance ??= new ApplicationManager();
                }
            }
            return _instance;
        }
    }
    
    private ApplicationManager()
    {
    }
    
    /// <summary>
    /// Event raised when an application is registered.
    /// </summary>
    public event EventHandler<ApplicationEventArgs>? ApplicationRegistered;
    
    /// <summary>
    /// Event raised when an application is unregistered.
    /// </summary>
    public event EventHandler<ApplicationEventArgs>? ApplicationUnregistered;
    
    /// <summary>
    /// Event raised when an application instance is started.
    /// </summary>
    public event EventHandler<ApplicationInstanceEventArgs>? InstanceStarted;
    
    /// <summary>
    /// Event raised when an application instance is stopped.
    /// </summary>
    public event EventHandler<ApplicationInstanceEventArgs>? InstanceStopped;
    
    /// <summary>
    /// Sets the canvas where application windows will be rendered.
    /// </summary>
    public void SetWindowCanvas(Canvas canvas)
    {
        _windowCanvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
    }
    
    /// <summary>
    /// Adds a path to search for application assemblies.
    /// </summary>
    public void AddSearchPath(string path)
    {
        if (!_applicationSearchPaths.Contains(path))
        {
            _applicationSearchPaths.Add(path);
        }
    }
    
    /// <summary>
    /// Removes a search path.
    /// </summary>
    public void RemoveSearchPath(string path)
    {
        _applicationSearchPaths.Remove(path);
    }
    
    /// <summary>
    /// Registers an application with the system.
    /// </summary>
    public bool RegisterApplication(IDosiApplication application)
    {
        if (application == null) throw new ArgumentNullException(nameof(application));
        
        if (_applications.ContainsKey(application.AppId))
        {
            return false; // Already registered
        }
        
        _applications[application.AppId] = application;
        application.OnLoad();
        
        ApplicationRegistered?.Invoke(this, new ApplicationEventArgs(application));
        return true;
    }
    
    /// <summary>
    /// Registers an application by type.
    /// </summary>
    public bool RegisterApplication<T>() where T : IDosiApplication, new()
    {
        return RegisterApplication(new T());
    }
    
    /// <summary>
    /// Unregisters an application from the system.
    /// </summary>
    public bool UnregisterApplication(string appId)
    {
        if (!_applications.TryGetValue(appId, out var application))
        {
            return false;
        }
        
        // Stop all running instances of this application
        var instancesToStop = _runningInstances.Values
            .Where(i => i.Application.AppId == appId)
            .ToList();
        
        foreach (var instance in instancesToStop)
        {
            StopInstance(instance.InstanceId);
        }
        
        application.OnUnload();
        _applications.Remove(appId);
        
        ApplicationUnregistered?.Invoke(this, new ApplicationEventArgs(application));
        return true;
    }
    
    /// <summary>
    /// Gets a registered application by its ID.
    /// </summary>
    public IDosiApplication? GetApplication(string appId)
    {
        return _applications.GetValueOrDefault(appId);
    }
    
    /// <summary>
    /// Gets all registered applications.
    /// </summary>
    public IEnumerable<IDosiApplication> GetAllApplications()
    {
        return _applications.Values.OrderBy(a => a.Name);
    }
    
    /// <summary>
    /// Gets applications by category.
    /// </summary>
    public IEnumerable<IDosiApplication> GetApplicationsByCategory(string category)
    {
        return _applications.Values
            .Where(a => a.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .OrderBy(a => a.Name);
    }
    
    /// <summary>
    /// Gets all unique application categories.
    /// </summary>
    public IEnumerable<string> GetCategories()
    {
        return _applications.Values
            .Select(a => a.Category)
            .Distinct()
            .OrderBy(c => c);
    }
    
    /// <summary>
    /// Checks if an application is registered.
    /// </summary>
    public bool IsApplicationRegistered(string appId)
    {
        return _applications.ContainsKey(appId);
    }
    
    /// <summary>
    /// Launches an application by its ID.
    /// </summary>
    public IDosiApplicationInstance? LaunchApplication(string appId)
    {
        if (!_applications.TryGetValue(appId, out var application))
        {
            return null;
        }
        
        return LaunchApplication(application);
    }
    
    /// <summary>
    /// Launches an application.
    /// </summary>
    public IDosiApplicationInstance LaunchApplication(IDosiApplication application)
    {
        if (application == null) throw new ArgumentNullException(nameof(application));
        
        // Check if multiple instances are allowed
        if (!application.AllowMultipleInstances)
        {
            var existingInstance = _runningInstances.Values
                .FirstOrDefault(i => i.Application.AppId == application.AppId);
            
            if (existingInstance != null)
            {
                // Focus existing instance instead
                WindowManager.Instance.BringToFront(existingInstance.MainWindow.WindowId);
                WindowManager.Instance.SetFocus(existingInstance.MainWindow.WindowId);
                return existingInstance;
            }
        }
        
        // Create new instance
        var instance = application.CreateInstance();
        _runningInstances[instance.InstanceId] = instance;
        
        // Add window to canvas
        if (_windowCanvas != null)
        {
            _windowCanvas.Children.Add(instance.MainWindow);
            
            // Subscribe to window close event
            instance.MainWindow.Closing += (_, _) =>
            {
                StopInstance(instance.InstanceId);
            };
        }
        
        // Start the instance
        instance.Start();
        
        InstanceStarted?.Invoke(this, new ApplicationInstanceEventArgs(instance));
        return instance;
    }
    
    /// <summary>
    /// Stops a running application instance.
    /// </summary>
    public bool StopInstance(Guid instanceId)
    {
        if (!_runningInstances.TryGetValue(instanceId, out var instance))
        {
            return false;
        }
        
        instance.Stop();
        instance.Dispose();
        _runningInstances.Remove(instanceId);
        
        InstanceStopped?.Invoke(this, new ApplicationInstanceEventArgs(instance));
        return true;
    }
    
    /// <summary>
    /// Gets a running instance by its ID.
    /// </summary>
    public IDosiApplicationInstance? GetInstance(Guid instanceId)
    {
        return _runningInstances.GetValueOrDefault(instanceId);
    }
    
    /// <summary>
    /// Gets all running instances.
    /// </summary>
    public IEnumerable<IDosiApplicationInstance> GetRunningInstances()
    {
        return _runningInstances.Values;
    }
    
    /// <summary>
    /// Gets all running instances of a specific application.
    /// </summary>
    public IEnumerable<IDosiApplicationInstance> GetRunningInstances(string appId)
    {
        return _runningInstances.Values.Where(i => i.Application.AppId == appId);
    }
    
    /// <summary>
    /// Gets the number of running instances.
    /// </summary>
    public int RunningInstanceCount => _runningInstances.Count;
    
    /// <summary>
    /// Gets the number of registered applications.
    /// </summary>
    public int ApplicationCount => _applications.Count;
    
    /// <summary>
    /// Loads applications from an assembly.
    /// </summary>
    public int LoadApplicationsFromAssembly(Assembly assembly)
    {
        if (assembly == null) throw new ArgumentNullException(nameof(assembly));
        
        var count = 0;
        var applicationTypes = assembly.GetTypes()
            .Where(t => typeof(IDosiApplication).IsAssignableFrom(t) 
                        && !t.IsInterface 
                        && !t.IsAbstract
                        && t.GetConstructor(Type.EmptyTypes) != null);
        
        foreach (var type in applicationTypes)
        {
            try
            {
                if (Activator.CreateInstance(type) is IDosiApplication application)
                {
                    if (RegisterApplication(application))
                    {
                        count++;
                    }
                }
            }
            catch
            {
                // Skip applications that fail to instantiate
            }
        }
        
        return count;
    }
    
    /// <summary>
    /// Loads applications from an assembly file.
    /// </summary>
    public int LoadApplicationsFromFile(string assemblyPath)
    {
        try
        {
            var assembly = Assembly.LoadFrom(assemblyPath);
            return LoadApplicationsFromAssembly(assembly);
        }
        catch
        {
            return 0;
        }
    }
    
    /// <summary>
    /// Scans search paths for application assemblies and loads them.
    /// </summary>
    public int ScanAndLoadApplications()
    {
        var count = 0;
        
        foreach (var searchPath in _applicationSearchPaths)
        {
            if (!Directory.Exists(searchPath)) continue;
            
            var dllFiles = Directory.GetFiles(searchPath, "*.dll", SearchOption.TopDirectoryOnly);
            
            foreach (var dllFile in dllFiles)
            {
                count += LoadApplicationsFromFile(dllFile);
            }
        }
        
        return count;
    }
    
    /// <summary>
    /// Loads all published applications from a user's Applications folder.
    /// Applications must be organized in subfolders with the following structure:
    /// <code>
    /// DOSI/Users/{username}/Applications/
    ///     AppName/
    ///         manifest.json    (required - contains app metadata)
    ///         AppName.dll      (required - the compiled application)
    ///         (other dependencies as needed)
    /// </code>
    /// Loose DLLs in the root Applications folder are ignored for organization.
    /// </summary>
    public int LoadUserApplications(string username)
    {
        var count = 0;
        var userAppsPath = Path.Combine(
            DOSI.Core.System.SystemConfiguration.DosiRootPath,
            "Users",
            username,
            "Applications"
        );
        
        if (!Directory.Exists(userAppsPath))
        {
            return 0;
        }
        
        // Only load from subfolders - each subfolder is a self-contained application
        // This keeps applications organized and prevents loose DLLs from cluttering the folder
        foreach (var appFolder in Directory.GetDirectories(userAppsPath))
        {
            try
            {
                var manifestPath = Path.Combine(appFolder, "manifest.json");
                if (!File.Exists(manifestPath))
                {
                    continue; // Skip folders without manifest - not a valid app folder
                }
                
                var manifestJson = File.ReadAllText(manifestPath);
                var manifest = JsonSerializer.Deserialize<PublishedAppManifest>(manifestJson);
                
                if (manifest == null || string.IsNullOrEmpty(manifest.MainAssembly))
                {
                    continue; // Invalid manifest
                }
                
                var dllPath = Path.Combine(appFolder, manifest.MainAssembly);
                if (!File.Exists(dllPath))
                {
                    continue; // DLL specified in manifest not found
                }
                
                // Load the assembly using a custom context that shares types with the default context
                // This ensures DosiWindow, DosiApplicationBase, etc. are the same types as the main app
                var loadContext = new SharedDependencyLoadContext(
                    $"UserApp_{manifest.Name}_{Guid.NewGuid()}",
                    appFolder
                );
                
                // Load from bytes to avoid file locking and caching issues
                var assembly = loadContext.LoadFromAssemblyPathFresh(dllPath);
                count += LoadApplicationsFromAssembly(assembly);
            }
            catch (Exception)
            {
                // Skip applications that fail to load - don't crash the whole system
                // Individual app failures shouldn't prevent other apps from loading
            }
        }
        
        return count;
    }
    
    /// <summary>
    /// Stops all running instances and unloads all applications.
    /// </summary>
    public void Shutdown()
    {
        // Stop all running instances
        foreach (var instanceId in _runningInstances.Keys.ToList())
        {
            StopInstance(instanceId);
        }
        
        // Unload all applications
        foreach (var appId in _applications.Keys.ToList())
        {
            UnregisterApplication(appId);
        }
    }
}

/// <summary>
/// Event args for application events.
/// </summary>
public class ApplicationEventArgs : EventArgs
{
    public ApplicationEventArgs(IDosiApplication application)
    {
        Application = application;
    }
    
    public IDosiApplication Application { get; }
    
    public override string ToString() => $"Application: {Application.Name} ({Application.AppId})";
}

/// <summary>
/// Event args for application instance events.
/// </summary>
public class ApplicationInstanceEventArgs : EventArgs
{
    public ApplicationInstanceEventArgs(IDosiApplicationInstance instance)
    {
        Instance = instance;
    }
    
    public IDosiApplicationInstance Instance { get; }
    
    public override string ToString() => $"Instance: {Instance.InstanceId} of {Instance.Application.Name}";
}

/// <summary>
/// Manifest for a published DOSI application.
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

/// <summary>
/// Custom AssemblyLoadContext that shares DOSI.Core, Avalonia, and System types with the default context.
/// This ensures that DosiWindow, DosiApplicationBase, etc. are the same types as the main application.
/// </summary>
public class SharedDependencyLoadContext : AssemblyLoadContext
{
    private readonly string _appFolder;
    
    // Assemblies that should be loaded from the default context (shared with main app)
    private static readonly string[] SharedAssemblyPrefixes = 
    {
        "DOSI.Core",
        "Avalonia",
        "System",
        "Microsoft",
        "netstandard",
        "mscorlib"
    };
    
    public SharedDependencyLoadContext(string name, string appFolder) : base(name, isCollectible: true)
    {
        _appFolder = appFolder;
    }
    
    /// <summary>
    /// Loads an assembly from a file path by reading bytes to avoid file locking and caching.
    /// </summary>
    public Assembly LoadFromAssemblyPathFresh(string assemblyPath)
    {
        // Read file bytes to avoid .NET caching the old assembly
        var assemblyBytes = File.ReadAllBytes(assemblyPath);
        using var stream = new MemoryStream(assemblyBytes);
        return LoadFromStream(stream);
    }
    
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        // Check if this is a shared assembly that should come from the default context
        if (assemblyName.Name != null && IsSharedAssembly(assemblyName.Name))
        {
            // Try to load from default context first
            try
            {
                return Default.LoadFromAssemblyName(assemblyName);
            }
            catch
            {
                // If not found in default context, continue to load from app folder
            }
        }
        
        // Try to load from the application's folder (using fresh bytes)
        var assemblyPath = Path.Combine(_appFolder, $"{assemblyName.Name}.dll");
        if (File.Exists(assemblyPath))
        {
            var assemblyBytes = File.ReadAllBytes(assemblyPath);
            using var stream = new MemoryStream(assemblyBytes);
            return LoadFromStream(stream);
        }
        
        // Let the default context handle it
        return null;
    }
    
    private static bool IsSharedAssembly(string assemblyName)
    {
        return SharedAssemblyPrefixes.Any(prefix => 
            assemblyName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
}
