using Avalonia;
using Avalonia.ReactiveUI;
using KR_1.UI;

BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
return;

static AppBuilder BuildAvaloniaApp()
    => AppBuilder.Configure<App>()
                 .UsePlatformDetect()
                 .WithInterFont()
                 .LogToTrace()
                 .UseReactiveUI();
