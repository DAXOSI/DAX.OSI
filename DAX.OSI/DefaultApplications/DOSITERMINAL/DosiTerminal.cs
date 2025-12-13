using System;
using Avalonia.Threading;
using DOSI.Core.Terminal;
using DOSI.Core.Windowing;

namespace DAX.OSI.DefaultApplications;

public class DosiTerminal : DosiWindow
{
    private readonly DosiTerminalControl _terminalControl;
    
    public DosiTerminal()
    {
        WindowTitle = "Terminal";
        Width = 700;
        Height = 450;
        
        // Create the terminal control and set it as window content
        _terminalControl = new DosiTerminalControl();
        WindowContent = _terminalControl;
        
        // Subscribe to close request from terminal (e.g., 'exit' command)
        _terminalControl.CloseRequested += (_, _) => CloseWindow();
        
        // Register terminal with manager
        TerminalManager.Instance.RegisterTerminal(WindowId, _terminalControl);
        
        // Focus terminal control when window is first shown
        AttachedToVisualTree += (_, _) =>
        {
            Dispatcher.UIThread.Post(() => _terminalControl.Focus(), DispatcherPriority.Loaded);
        };
        
        // Subscribe to window manager focus changes to focus terminal control
        WindowManager.Instance.FocusChanged += OnWindowFocusChanged;
    }
    
    private void OnWindowFocusChanged(object? sender, EventArgs e)
    {
        // Check if this window is now the focused window
        var focusedWindow = WindowManager.Instance.FocusedWindow;
        if (focusedWindow?.WindowId == WindowId)
        {
            // Focus the terminal control
            Dispatcher.UIThread.Post(() => _terminalControl.Focus(), DispatcherPriority.Input);
        }
    }
    
    public DosiTerminalControl TerminalControl => _terminalControl;
    
    public void WriteLine(string text)
    {
        _terminalControl.WriteLine(text);
    }
    
    public void WriteErrorLine(string text)
    {
        _terminalControl.WriteErrorLine(text);
    }
    
    public void WriteSystemLine(string text)
    {
        _terminalControl.WriteSystemLine(text);
    }
    
    public void ClearTerminal()
    {
        _terminalControl.Clear();
    }
    
    public string WorkingDirectory
    {
        get => _terminalControl.WorkingDirectory;
        set => _terminalControl.WorkingDirectory = value;
    }
    
    public string Prompt
    {
        get => _terminalControl.Prompt;
        set => _terminalControl.Prompt = value;
    }
}