using Avalonia.Layout;
using DOSI.Core.Animations;
using DOSI.Core.Windowing;

namespace DAX.OSI.UI;

public class BootScreen : DosiScreen
{
    private DosiLoadingAnim? _loadingAnim;

    public BootScreen()
    {
        Type = ScreenType.Boot;
        ScreenName = "Boot Screen";

        BuildContent();
    }

    private void BuildContent()
    {
        // Create loading animation centered on screen
        _loadingAnim = new DosiLoadingAnim
        {
            Size = 80,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        // Add to content panel
        ContentPanel?.Children.Add(_loadingAnim);
    }

    protected override void OnScreenActivated()
    {
        base.OnScreenActivated();
        
        // Start loading animation when screen is activated
        if (_loadingAnim != null)
        {
            _loadingAnim.IsActive = true;
        }
    }

    protected override void OnScreenDeactivated()
    {
        base.OnScreenDeactivated();
        
        // Stop loading animation when screen is deactivated
        if (_loadingAnim != null)
        {
            _loadingAnim.IsActive = false;
        }
    }
}