using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace _18._11._26_client_CrossPlatform;

public sealed class App : Application
{
    public override void Initialize()
    {
        // Без темы у TemplatedControl'ов (TextBox, Button) нет шаблона,
        // поэтому поля ввода попросту не отрисовываются.
        Styles.Add(new FluentTheme());
        var config = ClientConfig.Load();
        UiTheme.Apply(UiTheme.Parse(config.Theme));
        RequestedThemeVariant = UiTheme.Variant;
        UiTheme.SyncPlaceholders();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();

        base.OnFrameworkInitializationCompleted();
    }
}
