using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Zhishi.Core;

namespace Zhishi.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        AvaloniaXamlLoader.Load(this);

        var cfg = ProjectConfig.Current;
        this.Get<TextBlock>("AppNameText").Text = cfg.AppName;
        this.Get<TextBlock>("AppNameEnText").Text = cfg.AppNameEn.ToUpperInvariant();
        this.Get<TextBlock>("TaglineText").Text = cfg.Tagline;
        this.Get<TextBlock>("VersionText").Text = cfg.Version;
        this.Get<TextBlock>("DescriptionText").Text = cfg.Description;
        this.Get<TextBlock>("CopyrightText").Text = cfg.Copyright;
    }
}
