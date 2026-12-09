using System.IO.Abstractions.TestingHelpers;
using Shouldly;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.Infrastructure.Tests;

public class JsonSettingsStoreTests
{
    private static readonly string Path = MockUnixSupport.Path(@"C:\appdata\Tracksmith\settings.json");

    private readonly MockFileSystem _fs = new();

    private JsonSettingsStore Create() => new(_fs, Path);

    private static NameTemplate Template(params object[] parts) =>
        new(parts.Select(p => p is TagField field ? (TemplateSegment)new PlaceholderSegment(field) : new LiteralSegment((string)p)));

    [Fact]
    public void Missing_file_gives_the_defaults()
    {
        Create().Load().ShouldBe(AppSettings.Default);
    }

    [Fact]
    public void Settings_round_trip_through_the_file()
    {
        var saved = new AppSettings(
            MockUnixSupport.Path(@"C:\Music"),
            Template(TagField.TrackNumber, " - ", TagField.Title),
            Template(TagField.AlbumArtist, " (", TagField.Year, ")"),
            RenameFolders: true);

        Create().Save(saved);
        var loaded = Create().Load();

        loaded.LastFolder.ShouldBe(saved.LastFolder);
        loaded.RenameFolders.ShouldBeTrue();
        loaded.FileTemplate!.Segments.ShouldBe(saved.FileTemplate!.Segments);
        loaded.FolderTemplate!.Segments.ShouldBe(saved.FolderTemplate!.Segments);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public void The_theme_choice_round_trips_and_null_means_follow_the_system(bool? darkMode)
    {
        Create().Save(AppSettings.Default with { DarkMode = darkMode });

        Create().Load().DarkMode.ShouldBe(darkMode);
    }

    [Fact]
    public void Saving_creates_the_settings_folder()
    {
        Create().Save(AppSettings.Default with { LastFolder = "x" });

        _fs.File.Exists(Path).ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json at all")]
    [InlineData("{\"lastFolder\": 12, \"fileTemplate\": \"oops\"}")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{\"fileTemplate\":[{\"field\":\"NoSuchTag\"}]}")]
    public void A_corrupt_settings_file_falls_back_to_the_defaults(string content)
    {
        _fs.AddFile(Path, new MockFileData(content));

        Create().Load().ShouldBe(AppSettings.Default);
    }

    [Fact]
    public void A_template_with_an_unknown_tag_is_dropped_but_the_rest_is_kept()
    {
        _fs.AddFile(Path, new MockFileData("""{"lastFolder":"D:/a","fileTemplate":[{"field":"NoSuchTag"}]}"""));

        var loaded = Create().Load();

        loaded.LastFolder.ShouldBe("D:/a");
        loaded.FileTemplate.ShouldBeNull();
    }

    [Fact]
    public void A_file_that_cannot_be_written_does_not_throw()
    {
        _fs.AddDirectory(Path);

        Should.NotThrow(() => Create().Save(AppSettings.Default));
    }
}
