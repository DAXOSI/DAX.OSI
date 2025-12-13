using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DOSI.Core.Controls;
using DOSI.Core.Windowing;

namespace DAX.OSI.UI;

public class TestWindow : DosiWindow
{
    public TestWindow()
    {
        WindowTitle = "Test Window";
        Width = 600;
        Height = 400;
        
        // Create content with two DosiTextBox controls
        var stackPanel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Margin = new Thickness(20),
            Spacing = 15
        };
        
        // First text box - normal
        var textBox1 = new DosiTextBox
        {
            Placeholder = "Enter your name...",
            Width = 300,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        
        // Second text box - password
        var textBox2 = new DosiTextBox
        {
            Placeholder = "Enter your password...",
            PasswordChar = '●',
            Width = 300,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        
        // Labels
        var label1 = new TextBlock
        {
            Text = "Name:",
            Foreground = Brushes.Black,
            Margin = new Thickness(0, 0, 0, 5)
        };
        
        var label2 = new TextBlock
        {
            Text = "Password:",
            Foreground = Brushes.Black,
            Margin = new Thickness(0, 10, 0, 5)
        };
        
        stackPanel.Children.Add(label1);
        stackPanel.Children.Add(textBox1);
        stackPanel.Children.Add(label2);
        stackPanel.Children.Add(textBox2);
        
        WindowContent = stackPanel;
    }
}