using System;
using SaveOSC.OSC;
using SaveOSC.SQL_Integration;
using Avalonia;
using SaveOSC;

namespace SaveOSC
{

    class Program
    {

        static void Main(string[] args)
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        
        public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
    #if DEBUG
            .WithDeveloperTools()
    #endif
            .WithInterFont()
            .LogToTrace();
    }

    
    }
