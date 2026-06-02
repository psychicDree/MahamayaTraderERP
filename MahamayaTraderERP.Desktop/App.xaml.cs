namespace MahamayaTraderERP.Desktop;

/// <summary>The MAUI application; creates the main window hosting the Blazor UI.</summary>
public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new MainPage()) { Title = "Mahamaya Trader ERP" };
}
