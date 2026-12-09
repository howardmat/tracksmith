using System.IO.Abstractions;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tracksmith.Core;

namespace Tracksmith.Infrastructure;

/// <summary>Keeps settings in a small JSON file, for example <c>%AppData%/Tracksmith/settings.json</c>.</summary>
public sealed class JsonSettingsStore(IFileSystem fileSystem, string path) : ISettingsStore
{
    /// <inheritdoc />
    public AppSettings Load()
    {
        try
        {
            var dto = JsonSerializer.Deserialize(fileSystem.File.ReadAllText(path), SettingsJson.Default.SettingsDto);
            return dto is null ? AppSettings.Default : new AppSettings(dto.LastFolder, ToTemplate(dto.FileTemplate), ToTemplate(dto.FolderTemplate), dto.RenameFolders, dto.DarkMode);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // A missing, unreadable or damaged file just means a first-run experience.
            return AppSettings.Default;
        }
    }

    /// <inheritdoc />
    public void Save(AppSettings settings)
    {
        var dto = new SettingsDto(settings.LastFolder, ToSegments(settings.FileTemplate), ToSegments(settings.FolderTemplate), settings.RenameFolders, settings.DarkMode);
        try
        {
            fileSystem.Directory.CreateDirectory(fileSystem.Path.GetDirectoryName(path)!);
            fileSystem.File.WriteAllText(path, JsonSerializer.Serialize(dto, SettingsJson.Default.SettingsDto));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Settings are a convenience; losing one write must not disturb a rename session.
        }
    }

    private static List<SegmentDto>? ToSegments(NameTemplate? template) =>
        template?.Segments.Select(segment => segment switch
        {
            PlaceholderSegment placeholder => new SegmentDto(null, placeholder.Field.ToString()),
            LiteralSegment literal => new SegmentDto(literal.Text, null),
            _ => throw new ArgumentOutOfRangeException(nameof(template), segment, null),
        }).ToList();

    // A template with anything unrecognised is dropped whole, so a half-read pattern never appears.
    private static NameTemplate? ToTemplate(List<SegmentDto>? segments)
    {
        if (segments is null)
        {
            return null;
        }

        var result = new List<TemplateSegment>();
        foreach (var segment in segments)
        {
            if (segment is { Field: { } name } && Enum.TryParse<TagField>(name, out var field) && Enum.IsDefined(field))
            {
                result.Add(new PlaceholderSegment(field));
            }
            else if (segment is { Text: { } text, Field: null })
            {
                result.Add(new LiteralSegment(text));
            }
            else
            {
                return null;
            }
        }

        return new NameTemplate(result);
    }
}

internal sealed record SettingsDto(string? LastFolder, List<SegmentDto>? FileTemplate, List<SegmentDto>? FolderTemplate, bool RenameFolders, bool? DarkMode = null);

internal sealed record SegmentDto(string? Text, string? Field);

// Source generated, so the settings file reads and writes without reflection (safe for trimming).
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, WriteIndented = true)]
[JsonSerializable(typeof(SettingsDto))]
internal sealed partial class SettingsJson : JsonSerializerContext;


