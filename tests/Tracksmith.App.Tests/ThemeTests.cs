using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NSubstitute;
using Shouldly;
using Tracksmith.App.Services;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.App.Tests;

public class ThemeTests
{
    private static Views.MainWindow Open(ThemeVariant variant)
    {
        var vm = new MainWindowViewModel(Substitute.For<IFolderPicker>(), Substitute.For<IAudioFileScanner>(), Substitute.For<IRenameExecutor>(), Substitute.For<IDialogService>(), new InMemorySettingsStore());
        var window = new Views.MainWindow { DataContext = vm, RequestedThemeVariant = variant };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static Color ColorOf(Views.MainWindow window, string key) =>
        window.TryFindResource(key, window.ActualThemeVariant, out var value) && value is ISolidColorBrush brush
            ? brush.Color
            : throw new InvalidOperationException($"No brush named {key}.");

    // Fluent colours carry transparency, so each is flattened over what it sits on before measuring.
    private static Color Over(Color top, Color below)
    {
        var a = top.A / 255.0;
        byte Mix(byte t, byte b) => (byte)Math.Round((t * a) + (b * (1 - a)));
        return Color.FromRgb(Mix(top.R, below.R), Mix(top.G, below.G), Mix(top.B, below.B));
    }

    private static (Color Card, Func<string, Color> OnCard) CardSurface(Views.MainWindow window)
    {
        var card = Over(ColorOf(window, "CardBackgroundFillColorDefaultBrush"), ColorOf(window, "SolidBackgroundFillColorBaseBrush"));
        return (card, key => Over(ColorOf(window, key), card));
    }

    // WCAG 2.x relative luminance and contrast ratio.
    private static double Luminance(Color c)
    {
        static double Channel(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));
    }

    private static double Contrast(Color a, Color b)
    {
        var (hi, lo) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (hi + 0.05) / (lo + 0.05);
    }

    [AvaloniaFact]
    public void The_app_follows_the_operating_system_theme()
    {
        Avalonia.Application.Current!.RequestedThemeVariant.ShouldBe(ThemeVariant.Default);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Both_themes_apply_and_the_window_colours_follow_them(string name)
    {
        var variant = name == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;

        var window = Open(variant);

        window.ActualThemeVariant.ShouldBe(variant);
        var (card, _) = CardSurface(window);
        (Luminance(card) < 0.5).ShouldBe(name == "Dark");
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Text_and_icons_have_enough_contrast_in_each_theme(string name)
    {
        var window = Open(name == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light);
        var (card, onCard) = CardSurface(window);

        var accent = Over(ColorOf(window, "AccentFillColorDefaultBrush"), card);

        // Text needs 4.5:1; icons and other graphics 3:1.
        Contrast(onCard("TextFillColorPrimaryBrush"), card).ShouldBeGreaterThanOrEqualTo(4.5);
        Contrast(onCard("TextFillColorSecondaryBrush"), card).ShouldBeGreaterThanOrEqualTo(4.5);
        Contrast(onCard("SystemFillColorCriticalBrush"), card).ShouldBeGreaterThanOrEqualTo(4.5);
        Contrast(Over(ColorOf(window, "TextOnAccentFillColorPrimaryBrush"), accent), accent).ShouldBeGreaterThanOrEqualTo(4.5);
        Contrast(onCard("SystemFillColorSuccessBrush"), card).ShouldBeGreaterThanOrEqualTo(3);
        Contrast(onCard("SystemFillColorCautionBrush"), card).ShouldBeGreaterThanOrEqualTo(3);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Selected_text_in_a_text_box_can_be_read_and_stands_out_from_the_box(string name)
    {
        var window = Open(name == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light);
        var box = window.GetVisualDescendants().OfType<TextBox>().First();
        var (card, _) = CardSurface(window);
        var inputBackground = Over(((ISolidColorBrush)box.Background!).Color, card);

        var highlight = Over(((ISolidColorBrush)box.SelectionBrush!).Color, inputBackground);
        var selectedText = ((ISolidColorBrush)box.SelectionForegroundBrush!).Color;

        Contrast(selectedText, highlight).ShouldBeGreaterThanOrEqualTo(4.5);
        Contrast(highlight, inputBackground).ShouldBeGreaterThanOrEqualTo(1.5);
    }
}
