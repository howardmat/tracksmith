using System.IO.Abstractions.TestingHelpers;
using Shouldly;
using Xunit;

namespace Tracksmith.Infrastructure.Tests;

public class CrashLogTests
{
    private static readonly string Path = MockUnixSupport.Path(@"C:\appdata\Tracksmith\crash.log");

    private readonly MockFileSystem _fs = new();

    private CrashLog Create(int maxBytes = 64 * 1024) =>
        new(_fs, Path, () => new DateTimeOffset(2026, 12, 6, 10, 30, 0, TimeSpan.Zero), maxBytes);

    private static Exception Thrown(string message)
    {
        try
        {
            throw new InvalidOperationException(message);
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    [Fact]
    public void An_exception_is_written_with_a_timestamp_type_message_and_stack()
    {
        Create().Write(Thrown("boom"));

        var text = _fs.File.ReadAllText(Path);
        text.ShouldContain("2026-12-06T10:30:00");
        text.ShouldContain("System.InvalidOperationException: boom");
        text.ShouldContain(nameof(Thrown));
    }

    [Fact]
    public void Later_crashes_are_added_to_the_end()
    {
        var log = Create();

        log.Write(Thrown("first"));
        log.Write(Thrown("second"));

        var text = _fs.File.ReadAllText(Path);
        text.IndexOf("first", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("second", StringComparison.Ordinal));
    }

    [Fact]
    public void A_log_over_the_size_limit_starts_again_so_it_stays_small()
    {
        var log = Create(maxBytes: 200);

        log.Write(Thrown(new string('x', 300)));
        log.Write(Thrown("fresh"));

        var text = _fs.File.ReadAllText(Path);
        text.ShouldContain("fresh");
        text.ShouldNotContain("xxxxx");
    }

    [Fact]
    public void Writing_never_throws_even_when_the_file_is_unwritable()
    {
        _fs.AddDirectory(Path);

        Should.NotThrow(() => Create().Write(Thrown("boom")));
    }
}
