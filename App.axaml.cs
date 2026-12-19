using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using SaveOSC.OSC;
using SaveOSC.SQL_Integration;
using SaveOSC.ViewModels;
using SaveOSC.Views;

namespace SaveOSC;

public partial class App : Application
{
    private OSC_Communication? Masterosc;
    private PreviewWindow? preview;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Masterosc = new OSC_Communication();
            preview = new PreviewWindow(Masterosc);

            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(Masterosc, preview),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}