using Shouldly;
using Xunit;

namespace Tracksmith.Core.Tests;

public class AudioFileTypesTests
{
    [Theory]
    [InlineData("a.mp3")]
    [InlineData("a.flac")]
    [InlineData("a.m4a")]
    [InlineData("a.aac")]
    [InlineData("a.ogg")]
    [InlineData("a.opus")]
    [InlineData("a.wma")]
    [InlineData("a.wav")]
    [InlineData("a.aiff")]
    [InlineData("a.ape")]
    [InlineData("a.wv")]
    [InlineData("A.MP3")]
    [InlineData("dir.v2/a.Flac")]
    public void Q11_listed_extensions_are_audio(string fileName) =>
        AudioFileTypes.IsAudioFile(fileName).ShouldBeTrue();

    [Theory]
    [InlineData("cover.jpg")]
    [InlineData("notes.txt")]
    [InlineData("mp3")]
    [InlineData("song.mp3.bak")]
    [InlineData("noextension")]
    public void Q11_other_files_are_not_audio(string fileName) =>
        AudioFileTypes.IsAudioFile(fileName).ShouldBeFalse();
}
