namespace DOSI.Core.Terminal;

public delegate bool CommandHandler(DosiTerminalControl terminal, string[] args);

public class TerminalManager
{
    private static TerminalManager? _instance;
    private static readonly object Lock = new();
    
    private readonly Dictionary<Guid, DosiTerminalControl> _terminals = new();
    private readonly Dictionary<string, CommandHandler> _commands = new();
    private readonly Dictionary<string, string> _commandDescriptions = new();
    
    public static TerminalManager Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (Lock)
                {
                    _instance ??= new TerminalManager();
                }
            }
            return _instance;
        }
    }
    
    private TerminalManager()
    {
        RegisterBuiltInCommands();
    }
    
    public event EventHandler<TerminalEventArgs>? TerminalCreated;
    public event EventHandler<TerminalEventArgs>? TerminalClosed;
    public event EventHandler<CommandEventArgs>? CommandExecuted;
    public event EventHandler<CommandEventArgs>? UnknownCommand;
    public event EventHandler<OpenWindowRequestEventArgs>? OpenWindowRequested;
    
    private void RegisterBuiltInCommands()
    {
        RegisterCommand("help", "Show available commands", HelpCommand);
        RegisterCommand("clear", "Clear the terminal", ClearCommand);
        RegisterCommand("cls", "Clear the terminal", ClearCommand);
        RegisterCommand("echo", "Print text to terminal", EchoCommand);
        RegisterCommand("date", "Show current date and time", DateCommand);
        RegisterCommand("time", "Show current time", TimeCommand);
        RegisterCommand("version", "Show DOSI version", VersionCommand);
        RegisterCommand("history", "Show command history", HistoryCommand);
        RegisterCommand("whoami", "Show current user", WhoAmICommand);
        RegisterCommand("pwd", "Print working directory", PwdCommand);
        RegisterCommand("cd", "Change working directory", CdCommand);
        RegisterCommand("exit", "Close the terminal", ExitCommand);
        RegisterCommand("shutdown", "Shutdown the system (use -t <seconds> for timed shutdown)", ShutdownCommand);
        RegisterCommand("accent", "Open the accent changer window", AccentCommand);
        RegisterCommand("ide", "Open the DOSI IDE", IdeCommand);
    }
    
    public void RegisterCommand(string name, string description, CommandHandler handler)
    {
        var lowerName = name.ToLowerInvariant();
        _commands[lowerName] = handler;
        _commandDescriptions[lowerName] = description;
    }
    
    public void UnregisterCommand(string name)
    {
        var lowerName = name.ToLowerInvariant();
        _commands.Remove(lowerName);
        _commandDescriptions.Remove(lowerName);
    }
    
    public bool HasCommand(string name)
    {
        return _commands.ContainsKey(name.ToLowerInvariant());
    }
    
    public IEnumerable<string> GetCommandNames()
    {
        return _commands.Keys.OrderBy(k => k);
    }
    
    public string? GetCommandDescription(string name)
    {
        return _commandDescriptions.GetValueOrDefault(name.ToLowerInvariant());
    }
    
    public void ExecuteCommand(DosiTerminalControl terminal, string commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
        {
            terminal.WriteLine("");
            return;
        }
        
        // Write command to output
        terminal.WriteCommandLine(commandLine);
        
        // Parse command
        var parts = commandLine.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return;
        
        var cmd = parts[0].ToLowerInvariant();
        var args = parts.Skip(1).ToArray();
        
        // Find terminal ID
        var terminalId = GetTerminalId(terminal);
        
        // Try to execute command
        if (_commands.TryGetValue(cmd, out var handler))
        {
            try
            {
                handler(terminal, args);
            }
            catch (Exception ex)
            {
                terminal.WriteErrorLine($"Error executing command: {ex.Message}");
            }
        }
        else
        {
            // Unknown command
            terminal.WriteErrorLine($"Unknown command: {cmd}");
            terminal.WriteLine("Type 'help' for available commands.");
            UnknownCommand?.Invoke(this, new CommandEventArgs(terminalId, commandLine));
        }
        
        // Raise event
        CommandExecuted?.Invoke(this, new CommandEventArgs(terminalId, commandLine));
    }
    
    private Guid GetTerminalId(DosiTerminalControl terminal)
    {
        foreach (var kvp in _terminals)
        {
            if (kvp.Value == terminal)
                return kvp.Key;
        }
        return Guid.Empty;
    }
    
    public DosiTerminalControl CreateTerminal()
    {
        var terminal = new DosiTerminalControl();
        var id = Guid.NewGuid();
        
        _terminals[id] = terminal;
        
        TerminalCreated?.Invoke(this, new TerminalEventArgs(id, terminal));
        
        return terminal;
    }
    
    public void RegisterTerminal(Guid id, DosiTerminalControl terminal)
    {
        _terminals[id] = terminal;
    }
    
    public void UnregisterTerminal(Guid id)
    {
        if (_terminals.TryGetValue(id, out var terminal))
        {
            _terminals.Remove(id);
            TerminalClosed?.Invoke(this, new TerminalEventArgs(id, terminal));
        }
    }
    
    public void UnregisterTerminal(DosiTerminalControl terminal)
    {
        var id = GetTerminalId(terminal);
        if (id != Guid.Empty)
        {
            UnregisterTerminal(id);
        }
    }
    
    public DosiTerminalControl? GetTerminal(Guid id)
    {
        return _terminals.GetValueOrDefault(id);
    }
    
    public IEnumerable<DosiTerminalControl> GetAllTerminals()
    {
        return _terminals.Values;
    }
    
    public int TerminalCount => _terminals.Count;
    
    public void BroadcastMessage(string message)
    {
        foreach (var terminal in _terminals.Values)
        {
            terminal.WriteSystemLine(message);
        }
    }
    
    public void BroadcastError(string message)
    {
        foreach (var terminal in _terminals.Values)
        {
            terminal.WriteErrorLine(message);
        }
    }
    
    #region Built-in Commands
    
    private bool HelpCommand(DosiTerminalControl terminal, string[] args)
    {
        if (args.Length > 0)
        {
            // Show help for specific command
            var cmdName = args[0].ToLowerInvariant();
            if (_commandDescriptions.TryGetValue(cmdName, out var desc))
            {
                terminal.WriteSystemLine($"{cmdName}: {desc}");
            }
            else
            {
                terminal.WriteErrorLine($"Unknown command: {cmdName}");
            }
        }
        else
        {
            terminal.WriteSystemLine("Available commands:");
            var maxLen = _commands.Keys.Max(k => k.Length);
            foreach (var cmdName in GetCommandNames())
            {
                var desc = _commandDescriptions.GetValueOrDefault(cmdName, "No description");
                terminal.WriteLine($"  {cmdName.PadRight(maxLen + 2)} - {desc}");
            }
        }
        return true;
    }
    
    private bool ClearCommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.Clear();
        return true;
    }
    
    private bool EchoCommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.WriteLine(string.Join(" ", args));
        return true;
    }
    
    private bool DateCommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.WriteLine(DateTime.Now.ToString("D"));
        return true;
    }
    
    private bool TimeCommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.WriteLine(DateTime.Now.ToString("T"));
        return true;
    }
    
    private bool VersionCommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.WriteSystemLine("DOSI Operating System Interface");
        terminal.WriteLine("  Version: 1.0.0");
        terminal.WriteLine("  Terminal: 1.0.0");
        terminal.WriteLine($"  Runtime: .NET {Environment.Version}");
        return true;
    }
    
    private bool HistoryCommand(DosiTerminalControl terminal, string[] args)
    {
        var history = terminal.GetCommandHistory();
        if (history.Count == 0)
        {
            terminal.WriteLine("No commands in history.");
        }
        else
        {
            for (int i = 0; i < history.Count; i++)
            {
                terminal.WriteLine($"  {i + 1}: {history[i]}");
            }
        }
        return true;
    }
    
    private bool WhoAmICommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.WriteLine(Environment.UserName);
        return true;
    }
    
    private bool PwdCommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.WriteLine(terminal.WorkingDirectory);
        return true;
    }
    
    private bool CdCommand(DosiTerminalControl terminal, string[] args)
    {
        if (args.Length == 0)
        {
            terminal.WorkingDirectory = "~";
        }
        else
        {
            var newDir = args[0];
            if (newDir == "..")
            {
                var current = terminal.WorkingDirectory;
                if (current != "~" && current.Contains('/'))
                {
                    var lastSlash = current.LastIndexOf('/');
                    terminal.WorkingDirectory = lastSlash > 0 ? current.Substring(0, lastSlash) : "~";
                }
                else
                {
                    terminal.WorkingDirectory = "~";
                }
            }
            else if (newDir.StartsWith("/") || newDir.StartsWith("~"))
            {
                terminal.WorkingDirectory = newDir;
            }
            else
            {
                var current = terminal.WorkingDirectory;
                terminal.WorkingDirectory = current == "~" ? $"~/{newDir}" : $"{current}/{newDir}";
            }
        }
        return true;
    }
    
    private bool ExitCommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.RequestClose();
        return true;
    }
    
    private CancellationTokenSource? _shutdownCancellation;
    
    public event EventHandler? ShutdownRequested;
    
    private bool ShutdownCommand(DosiTerminalControl terminal, string[] args)
    {
        // Check for -t flag for timed shutdown
        if (args.Length >= 2 && args[0].ToLowerInvariant() == "-t")
        {
            if (int.TryParse(args[1], out var seconds) && seconds > 0)
            {
                // Cancel any existing shutdown timer
                _shutdownCancellation?.Cancel();
                _shutdownCancellation = new CancellationTokenSource();
                
                terminal.WriteSystemLine($"System will shutdown in {seconds} seconds...");
                terminal.WriteLine("Type 'shutdown -c' to cancel.");
                
                // Start timed shutdown
                StartTimedShutdown(seconds, _shutdownCancellation.Token);
                return true;
            }
            else
            {
                terminal.WriteErrorLine("Invalid time value. Usage: shutdown -t <seconds>");
                return false;
            }
        }
        
        // Check for -c flag to cancel shutdown
        if (args.Length >= 1 && args[0].ToLowerInvariant() == "-c")
        {
            if (_shutdownCancellation != null)
            {
                _shutdownCancellation.Cancel();
                _shutdownCancellation = null;
                terminal.WriteSystemLine("Shutdown cancelled.");
            }
            else
            {
                terminal.WriteLine("No shutdown in progress.");
            }
            return true;
        }
        
        // Immediate shutdown
        terminal.WriteSystemLine("Shutting down DOSI...");
        PerformShutdown();
        return true;
    }
    
    private async void StartTimedShutdown(int seconds, CancellationToken cancellationToken)
    {
        try
        {
            var remaining = seconds;
            while (remaining > 0)
            {
                await Task.Delay(1000, cancellationToken);
                remaining--;
                
                if (remaining > 0 && (remaining <= 5 || remaining % 10 == 0))
                {
                    BroadcastMessage($"Shutdown in {remaining} seconds...");
                }
            }
            
            if (!cancellationToken.IsCancellationRequested)
            {
                BroadcastMessage("Shutting down DOSI...");
                await Task.Delay(500, cancellationToken);
                PerformShutdown();
            }
        }
        catch (TaskCanceledException)
        {
            // Shutdown was cancelled, do nothing
        }
    }
    
    private void PerformShutdown()
    {
        // Notify all listeners that shutdown is requested
        ShutdownRequested?.Invoke(this, EventArgs.Empty);
        
        // Close all terminals
        foreach (var terminalId in _terminals.Keys.ToList())
        {
            var terminal = _terminals[terminalId];
            terminal.RequestClose();
        }
        _terminals.Clear();
        
        // Request application shutdown
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.Shutdown();
            }
        });
    }
    
    private bool AccentCommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.WriteSystemLine("Opening Accent Changer...");
        OpenWindowRequested?.Invoke(this, new OpenWindowRequestEventArgs("AccentChanger"));
        return true;
    }
    
    
    private bool IdeCommand(DosiTerminalControl terminal, string[] args)
    {
        terminal.WriteSystemLine("Opening DOSI IDE...");
        OpenWindowRequested?.Invoke(this, new OpenWindowRequestEventArgs("DosiIde"));
        return true;
    }
    
    #endregion
}

public class TerminalEventArgs : EventArgs
{
    public TerminalEventArgs(Guid terminalId, DosiTerminalControl terminal)
    {
        TerminalId = terminalId;
        Terminal = terminal;
    }
    
    public Guid TerminalId { get; }
    public DosiTerminalControl Terminal { get; }
    
    public override string ToString() => $"Terminal {TerminalId}: {Terminal.WorkingDirectory}";
}

public class CommandEventArgs : EventArgs
{
    public CommandEventArgs(Guid terminalId, string command)
    {
        TerminalId = terminalId;
        Command = command;
    }
    
    public Guid TerminalId { get; }
    public string Command { get; }
    
    public override string ToString() => $"Terminal {TerminalId}: {Command}";
}

public class OpenWindowRequestEventArgs : EventArgs
{
    public string WindowType { get; }
    public object? Parameter { get; }
    
    public OpenWindowRequestEventArgs(string windowType, object? parameter = null)
    {
        WindowType = windowType;
        Parameter = parameter;
    }
    
    public override string ToString() => Parameter != null 
        ? $"Open Window: {WindowType} (Parameter: {Parameter})" 
        : $"Open Window: {WindowType}";
}
