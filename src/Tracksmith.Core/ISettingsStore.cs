namespace Tracksmith.Core;

/// <summary>Keeps <see cref="AppSettings"/> between sessions. The file is tiny, so both calls are synchronous.</summary>
public interface ISettingsStore
{
    /// <summary>Reads the settings. Never throws: a missing or damaged store gives <see cref="AppSettings.Default"/>.</summary>
    /// <returns>The remembered settings.</returns>
    AppSettings Load();

    /// <summary>Writes the settings. Never throws: settings are a convenience, so a failed write is ignored.</summary>
    /// <param name="settings">The settings to remember.</param>
    void Save(AppSettings settings);
}
