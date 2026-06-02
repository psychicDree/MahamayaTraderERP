using Microsoft.UI.Xaml;

namespace MahamayaTraderERP.Desktop.WinUI;

/// <summary>The WinUI entry point that bootstraps the shared MAUI app.</summary>
public partial class App : MauiWinUIApplication
{
    public App()
    {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
